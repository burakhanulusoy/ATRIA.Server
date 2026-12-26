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
// NÖBETÇİ: birden çok API varsa kesintileri sadece biri takip eder, yoksa her kesinti için iki e-posta giderdi. Nöbet ortak
// bellekte durur (ISharedStore), nöbetçi 30 saniyede bir uzatır; kapanır ya da çökerse 90 saniye içinde başka API alır.
// Redis kapalıyken nöbet paylaşılamaz ve her API kendini nöbetçi sanır; o zaman tekrarı veritabanı önler: başka API'nin
// açtığı kesinti kontrolden hemen sonra oradan öğrenilir (SyncIncidentsAsync), ikinci kez açılmaz ve duyurulmaz.
//
// Singleton, çünkü "üst üste kaç kez cevap vermedi" bilgisi turlar arasında BELLEKTE tutulur. Veritabanına güvenilmez:
// bozulan veritabanıysa da kesinti fark edilmeli ve e-posta gitmeli. Kaydedilemeyen sonuçlar bellekte bekler,
// veritabanı dönünce yazılır. Nöbeti yeni alan API süren kesintileri veritabanından öğrenir.
//
// E-posta KUYRUKSUZ gönderilir: Hangfire kuyruğu da aynı veritabanında. Bildirim veritabanına yazılır: bozulan veritabanıysa
// bellekte bekler, veritabanı dönünce gider.
public class SystemHealthMonitor(
    IServiceScopeFactory scopeFactory,
    ISystemHealthChecker healthChecker,
    ISharedStore store,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<SystemHealthMonitor> logger)
{
    private const int MaxUnsavedSamples = 5000;   // Yaklaşık 2 gün; daha uzun kesintide en eskiler atılır
    private const int MaxErrorLength = 300;
    private const string DutyKey = "system-health:duty";
    private const string RecentCheckKey = "system-health:recent-check";
    private static readonly TimeSpan TimerSlack = TimeSpan.FromSeconds(5);   // Zamanlayıcı birkaç milisaniye erken gelirse tur kaçmasın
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
    private readonly string apiId = Guid.NewGuid().ToString("N");   // Bu API'nin nöbet defterindeki adı
    private bool isOnDuty;
    private DateTime nextRoundAt = DateTime.MinValue;
    private DateTime lastCleanupAt = DateTime.MinValue;

    // 30 saniyede bir çağrılır: nöbet bu API'deyse ve 5 dakika dolduysa bir tur yapar
    public async Task RunScheduledAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!await TryKeepDutyAsync() || DateTime.UtcNow < nextRoundAt)
            {
                return;
            }

            nextRoundAt = DateTime.UtcNow + SystemHealthRules.CheckInterval - TimerSlack;
            await store.SetAsync(RecentCheckKey, "1", SystemHealthRules.ManualCheckGap);
            await RunRoundAsync(cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    // "Şimdi kontrol et". Son 1 dakikada herhangi bir API baktıysa hiçbir şey yapmaz ve false döner.
    public async Task<bool> TryRunManualAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!await store.TryTakeAsync(RecentCheckKey, SystemHealthRules.ManualCheckGap))
            {
                return false;
            }

            if (await TryKeepDutyAsync())
            {
                await RunRoundAsync(cancellationToken);
            }
            else
            {
                // Nöbetçi başka API: sonuç kaydedilir, ekran yenilenir; kesintiyi yine nöbetçi takip eder
                await CheckServicesAsync(cancellationToken);
                await SaveAsync();
            }

            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    // API kapanırken: nöbet hemen boşalsın
    public async Task LeaveDutyAsync()
    {
        if (isOnDuty)
        {
            isOnDuty = false;
            await store.RemoveAsync(DutyKey);
        }
    }

    // Nöbet boşsa alır, bu API'deyse süresini uzatır. Başkasındaysa false.
    private async Task<bool> TryKeepDutyAsync()
    {
        bool wasOnDuty = isOnDuty;
        isOnDuty = await store.TryHoldAsync(DutyKey, apiId, SystemHealthRules.DutyLifetime);

        if (isOnDuty && !wasOnDuty)
        {
            logger.LogInformation("Sistem durumu nöbeti bu API'de.");
            nextRoundAt = DateTime.MinValue;

            foreach (ServiceState state in states.Values)
            {
                state.ResetFailures();   // Önceki nöbetten kalan sayım eskidir
            }
        }

        return isOnDuty;
    }

    // ---------- BİR TUR ----------

    private async Task RunRoundAsync(CancellationToken cancellationToken)
    {
        (IReadOnlyList<ServiceCheckOutcome> outcomes, DateTime now) = await CheckServicesAsync(cancellationToken);

        await SyncIncidentsAsync();
        foreach (ServiceCheckOutcome outcome in outcomes)
        {
            Track(outcome, now);
        }

        // Önce kayıt, sonra e-posta (ve e-postanın gittiği bilgisi). Buradan sonrası yarıda kesilmez.
        await SaveAsync();
        await SendNotificationsAsync();
        await SendAlertsAsync();
        await SaveAsync();
        await CleanUpAsync(now);
    }

    private async Task<(IReadOnlyList<ServiceCheckOutcome> Outcomes, DateTime CheckedAt)> CheckServicesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ServiceCheckOutcome> outcomes = await healthChecker.CheckAllAsync(cancellationToken);
        DateTime now = DateTime.UtcNow;

        unsavedSamples.AddRange(outcomes.Select(outcome => new ServiceHealthSample
        {
            Service = outcome.Service,
            CheckedAt = now,
            Status = outcome.Status,
            ResponseMs = outcome.ResponseMs,
            Error = Shorten(outcome.Error)
        }));

        return (outcomes, now);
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

        state.ResetFailures();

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
            // Kesintiyi başka API az önce açtıysa e-postasını da o gönderiyordur. Göndermediyse sonraki turda bu API gönderir.
            if (state.Incident is not ServiceIncident incident || state.IsLearnedThisRound)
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

    // Süren kesintilerin doğrusu veritabanındadır: başka API'nin açtığını öğrenir, kapattığını bırakır
    private async Task SyncIncidentsAsync()
    {
        IReadOnlyList<ServiceIncident>? openIncidents = await TryGetOpenIncidentsAsync();

        foreach ((MonitoredService service, ServiceState state) in states)
        {
            state.IsLearnedThisRound = false;

            // Henüz kaydedilememiş ya da bitiş e-postası bekleyen kesinti bu API'nindir
            bool isOwnWork = state.Incident is not null && (!state.HasOpenIncident || unsavedIncidents.Contains(state.Incident));
            if (openIncidents is null || isOwnWork)
            {
                continue;
            }

            ServiceIncident? saved = openIncidents.FirstOrDefault(i => i.Service == service);
            if (saved is null && state.Incident is not null)
            {
                state.ResetFailures();   // Başka API kapatmış
            }

            state.IsLearnedThisRound = saved is not null && state.Incident is null;
            state.Incident = saved;
        }
    }

    // null: veritabanına ulaşılamadı
    private async Task<IReadOnlyList<ServiceIncident>?> TryGetOpenIncidentsAsync()
    {
        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ISystemHealthStore>().GetOpenIncidentsAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Süren kesintiler okunamadı, bellekteki bilgiyle devam ediliyor.");
            return null;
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
            ISystemHealthStore healthStore = scope.ServiceProvider.GetRequiredService<ISystemHealthStore>();

            await healthStore.SaveAsync(unsavedSamples, unsavedIncidents, CancellationToken.None);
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
            ISystemHealthStore healthStore = scope.ServiceProvider.GetRequiredService<ISystemHealthStore>();

            await healthStore.DeleteOldAsync(now - SystemHealthRules.SampleRetention, now - SystemHealthRules.IncidentRetention, CancellationToken.None);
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
        public bool IsLearnedThisRound { get; set; }   // Kesintiyi başka API açmış, bu turda öğrenildi

        public bool HasOpenIncident
        {
            get { return Incident is { EndedAt: null }; }
        }

        public void ResetFailures()
        {
            FailureCount = 0;
            FirstFailedAt = null;
        }
    }
}