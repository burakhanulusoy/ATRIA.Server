using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Application.Options;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ATRIA.Application.Features.SystemHealth.Services;

// Bir kontrol turu: servislere bak → sonucu kaydet → kesinti başladıysa ya da bittiyse uygulama sahibine bildirim ve e-posta.
// Çağıranlar: SystemHealthService (5 dakikada bir) ve "Şimdi kontrol et".
//
// Singleton, çünkü "üst üste kaç kez cevap vermedi" bilgisi turlar arasında BELLEKTE tutulur. Veritabanına güvenilmez:
// bozulan veritabanıysa da kesinti fark edilmeli ve e-posta gitmeli. Kaydedilemeyen sonuçlar bellekte bekler,
// veritabanı dönünce yazılır. Uygulama yeniden başlarsa süren kesintiler veritabanından geri yüklenir.
//
// E-posta KUYRUKSUZ gönderilir: Hangfire kuyruğu da aynı veritabanında. Bildirim veritabanına yazılır: bozulan veritabanıysa
// bellekte bekler, veritabanı dönünce gider.
public class SystemHealthMonitor(
    IServiceScopeFactory scopeFactory,
    ISystemHealthChecker healthChecker,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<SystemHealthMonitor> logger)
{
    private const int MaxUnsavedSamples = 5000;   // Yaklaşık 2 gün; daha uzun kesintide en eskiler atılır
    private const int MaxErrorLength = 300;
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromDays(1);
    private static readonly TimeSpan EmailTimeout = TimeSpan.FromSeconds(30);
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // Aynı anda tek tur: otomatik kontrolle düğme çakışmasın
    private readonly SemaphoreSlim gate = new(1, 1);

    private readonly Dictionary<MonitoredService, ServiceState> states =
        Enum.GetValues<MonitoredService>().ToDictionary(service => service, _ => new ServiceState());

    private readonly List<ServiceHealthSample> unsavedSamples = [];
    private readonly HashSet<ServiceIncident> unsavedIncidents = [];
    private readonly Queue<ServiceChange> unsentChanges = new();
    private bool openIncidentsLoaded;
    private DateTime lastCheckedAt = DateTime.MinValue;
    private DateTime lastCleanupAt = DateTime.MinValue;

    // Son kontrolün üzerinden minimumGap geçmediyse hiçbir şey yapmaz ve false döner
    public async Task<bool> TryRunAsync(TimeSpan minimumGap, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (DateTime.UtcNow - lastCheckedAt < minimumGap)
            {
                return false;
            }

            await LoadOpenIncidentsAsync();

            IReadOnlyList<ServiceCheckOutcome> outcomes = await healthChecker.CheckAllAsync(cancellationToken);
            DateTime now = DateTime.UtcNow;
            lastCheckedAt = now;

            foreach (ServiceCheckOutcome outcome in outcomes)
            {
                unsavedSamples.Add(new ServiceHealthSample
                {
                    Service = outcome.Service,
                    CheckedAt = now,
                    Status = outcome.Status,
                    ResponseMs = outcome.ResponseMs,
                    Error = Shorten(outcome.Error)
                });

                Track(outcome, now);
            }

            // Önce kayıt, sonra e-posta (ve e-postanın gittiği bilgisi). Buradan sonrası yarıda kesilmez.
            await SaveAsync();
            await SendNotificationsAsync();
            await SendAlertsAsync();
            await SaveAsync();
            await CleanUpAsync(now);

            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    // ---------- KESİNTİ TAKİBİ ----------

    private void Track(ServiceCheckOutcome outcome, DateTime now)
    {
        ServiceState state = states[outcome.Service];

        if (outcome.Status == ServiceHealthStatus.Down)
        {
            state.FailureCount++;
            state.FirstFailedAt ??= now;

            bool isConfirmed = state.FailureCount >= SystemHealthRules.FailuresToConfirm
                && now - state.FirstFailedAt.Value >= SystemHealthRules.ConfirmAfter;

            if (isConfirmed && !state.HasOpenIncident)
            {
                state.Incident = new ServiceIncident
                {
                    Service = outcome.Service,
                    StartedAt = state.FirstFailedAt.Value,
                    Error = Shorten(outcome.Error)
                };
                unsavedIncidents.Add(state.Incident);
                unsentChanges.Enqueue(new ServiceChange(outcome.Service, state.Incident.StartedAt, null));
                logger.LogWarning("Servis cevap vermiyor: {Service}. Hata: {Error}", outcome.Service, outcome.Error);
            }

            return;
        }

        state.FailureCount = 0;
        state.FirstFailedAt = null;

        if (state.HasOpenIncident)
        {
            state.Incident!.EndedAt = now;
            unsavedIncidents.Add(state.Incident);
            unsentChanges.Enqueue(new ServiceChange(outcome.Service, state.Incident.StartedAt, now));
            logger.LogInformation("Servis yeniden çalışıyor: {Service}", outcome.Service);
        }
    }
    // ---------- BİLDİRİMLER (uygulama sahibinin zili) ----------

    private async Task SendNotificationsAsync()
    {
        // Yazılamayan sıranın başında kalır, sonraki turda yeniden denenir
        while (unsentChanges.TryPeek(out ServiceChange? change) && await TryNotifyAsync(change))
        {
            unsentChanges.Dequeue();
        }
    }

    private async Task<bool> TryNotifyAsync(ServiceChange change)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        OwnerNotificationSender sender = scope.ServiceProvider.GetRequiredService<OwnerNotificationSender>();

        return change.EndedAt is DateTime endedAt
            ? await sender.SendAsync(NotificationKind.OwnerServiceRecovered,
                OwnerNotificationTexts.ServiceRecovered(change.Service, endedAt - change.StartedAt))
            : await sender.SendAsync(NotificationKind.OwnerServiceDown,
                OwnerNotificationTexts.ServiceDown(change.Service, change.StartedAt));
    }

    // ---------- UYARI E-POSTALARI ----------

    private async Task SendAlertsAsync()
    {
        foreach (ServiceState state in states.Values)
        {
            if (state.Incident is not ServiceIncident incident)
            {
                continue;
            }

            if (incident.EndedAt is null)
            {
                // Bozulan e-postanın kendisiyse gönderilemez, sadece panelde görünür
                if (incident.AlertSentAt is null && incident.Service != MonitoredService.Email && await TrySendAsync(incident))
                {
                    incident.AlertSentAt = DateTime.UtcNow;
                    unsavedIncidents.Add(incident);
                }

                continue;
            }

            // "Yeniden çalışıyor" sadece "cevap vermiyor" gittiyse anlamlı. Gönderilemezse sonraki turda yine denenir.
            if (incident.AlertSentAt is not null)
            {
                if (!await TrySendAsync(incident))
                {
                    continue;
                }

                incident.RecoverySentAt = DateTime.UtcNow;
                unsavedIncidents.Add(incident);
            }

            state.Incident = null;
        }
    }

    private async Task<bool> TrySendAsync(ServiceIncident incident)
    {
        string? toEmail = healthOptions.Value.AlertEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Uyarı e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
            return false;
        }

        try
        {
            using var timeout = new CancellationTokenSource(EmailTimeout);
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            IEmailService emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

            await emailService.SendServiceAlertAsync(BuildEmail(incident, toEmail.Trim()), timeout.Token);
            return true;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Sistem durumu uyarı e-postası gönderilemedi: {Service}", incident.Service);
            return false;
        }
    }

    private static ServiceAlertEmail BuildEmail(ServiceIncident incident, string toEmail)
    {
        SystemHealthTexts.ServiceText text = SystemHealthTexts.For(incident.Service);
        DateTime end = incident.EndedAt ?? DateTime.UtcNow;

        return new ServiceAlertEmail(
            ToEmail: toEmail,
            IsRecovered: incident.EndedAt is not null,
            ServiceName: SystemHealthTexts.FullName(incident.Service),
            ImpactText: text.Impact,
            StartedAtText: Format(incident.StartedAt),
            EndedAtText: incident.EndedAt is DateTime endedAt ? Format(endedAt) : null,
            DurationText: SystemHealthTexts.Duration(end - incident.StartedAt),
            ErrorText: incident.Error ?? "Ayrıntı yok");
    }

    private static string Format(DateTime utcTime)
    {
        return AppTimeZone.ToTurkeyTime(utcTime).ToString("d MMMM yyyy, HH:mm", Turkish);
    }

    // ---------- VERİTABANI (ulaşılamazsa tur bozulmaz) ----------

    private async Task LoadOpenIncidentsAsync()
    {
        if (openIncidentsLoaded)
        {
            return;
        }

        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            ISystemHealthStore store = scope.ServiceProvider.GetRequiredService<ISystemHealthStore>();

            foreach (ServiceIncident incident in await store.GetOpenIncidentsAsync(CancellationToken.None))
            {
                ServiceState state = states[incident.Service];
                if (state.Incident is null)
                {
                    state.Incident = incident;
                    state.FailureCount = SystemHealthRules.FailuresToConfirm;
                    state.FirstFailedAt = incident.StartedAt;
                }
            }

            openIncidentsLoaded = true;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Süren kesintiler yüklenemedi, sonraki turda yeniden denenecek.");
        }
    }

    private async Task SaveAsync()
    {
        if (unsavedSamples.Count == 0 && unsavedIncidents.Count == 0)
        {
            return;
        }

        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            ISystemHealthStore store = scope.ServiceProvider.GetRequiredService<ISystemHealthStore>();

            await store.SaveAsync(unsavedSamples, unsavedIncidents, CancellationToken.None);
            unsavedSamples.Clear();
            unsavedIncidents.Clear();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Kontrol sonuçları kaydedilemedi, {Count} sonuç bellekte bekliyor.", unsavedSamples.Count);

            if (unsavedSamples.Count > MaxUnsavedSamples)
            {
                unsavedSamples.RemoveRange(0, unsavedSamples.Count - MaxUnsavedSamples);
            }
        }
    }

    // Günde bir: süresi dolan sonuçları ve kesintileri siler
    private async Task CleanUpAsync(DateTime now)
    {
        if (now - lastCleanupAt < CleanupInterval)
        {
            return;
        }

        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            ISystemHealthStore store = scope.ServiceProvider.GetRequiredService<ISystemHealthStore>();

            await store.DeleteOldAsync(now - SystemHealthRules.SampleRetention, now - SystemHealthRules.IncidentRetention, CancellationToken.None);
            lastCleanupAt = now;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Eski kontrol sonuçları silinemedi.");
        }
    }

    private static string? Shorten(string? text)
    {
        return text is { Length: > MaxErrorLength } ? text[..MaxErrorLength] : text;
    }


    // Başlayan (EndedAt boş) ya da biten kesinti: bildirimi gönderilene kadar bekler
    private sealed record ServiceChange(MonitoredService Service, DateTime StartedAt, DateTime? EndedAt);

    // Bir servisin turlar arasında bellekte tutulan durumu
    private sealed class ServiceState
    {
        public int FailureCount { get; set; }
        public DateTime? FirstFailedAt { get; set; }
        public ServiceIncident? Incident { get; set; }

        public bool HasOpenIncident
        {
            get { return Incident is { EndedAt: null }; }
        }
    }
}