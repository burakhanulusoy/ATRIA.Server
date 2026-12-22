using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Application.Features.SystemHealth.Results;
using ATRIA.Application.Helpers;
using ATRIA.Application.Options;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ATRIA.Application.Features.SystemHealth.Services;

// Sistem durumu sayfasının verisi. Sayfa açılınca ve "Şimdi kontrol et"ten sonra aynı cevap döner.
public class SystemHealthReportBuilder(
    ISystemHealthStore healthStore,
    IBackgroundJobMonitor jobMonitor,
    IOptions<SystemHealthOptions> healthOptions)
{
    public async Task<SystemHealthResult> BuildAsync(CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        // 7 gün: bugün ve önceki 6 gün, Türkiye saatiyle gece yarısından
        DateTime historyStart = AppTimeZone.TurkeyDayStartUtc(AppTimeZone.TodayInTurkey().AddDays(1 - SystemHealthRules.HistoryDays));

        IReadOnlyList<HealthSampleRow> samples = await healthStore.GetSamplesSinceAsync(historyStart, cancellationToken);
        IReadOnlyList<ServiceIncident> incidents = await healthStore.GetIncidentsSinceAsync(historyStart, cancellationToken);
        BackgroundJobsSnapshot jobs = await jobMonitor.GetSnapshotAsync(cancellationToken);

        ILookup<MonitoredService, HealthSampleRow> byService = samples.ToLookup(s => s.Service);
        List<ServiceHealthResult> services = Enum.GetValues<MonitoredService>()
            .Select(service => ToServiceResult(service, byService[service].ToList(), historyStart, now))
            .OrderBy(s => SortOrder(s.Status))      // OrderBy sırayı korur: eşitler ekrandaki doğal sırada kalır
            .ToList();

        DateTime? lastCheckedAt = samples.Count > 0 ? samples[^1].CheckedAt : null;
        string? alertEmail = healthOptions.Value.AlertEmail;

        var result = new SystemHealthResult
        {
            LastCheckedAt = lastCheckedAt,
            NextManualCheckAt = lastCheckedAt + SystemHealthRules.ManualCheckGap,
            AlertEmail = string.IsNullOrWhiteSpace(alertEmail) ? null : ContactMask.Email(alertEmail.Trim()),
            HistoryStartsAt = historyStart,
            CellHours = SystemHealthRules.CellHours,
            Services = services,
            BackgroundJobs = ToJobsResult(jobs),
            RecentEvents = BuildEvents(byService, samples, incidents, now)
        };

        FillOverall(result, now);
        return result;
    }

    private static ServiceHealthResult ToServiceResult(MonitoredService service, List<HealthSampleRow> samples, DateTime historyStart, DateTime now)
    {
        SystemHealthTexts.ServiceText text = SystemHealthTexts.For(service);
        HealthSampleRow? latest = samples.Count > 0 ? samples[^1] : null;
        bool hasResponse = latest?.Status is ServiceHealthStatus.Healthy or ServiceHealthStatus.Slow;

        return new ServiceHealthResult
        {
            Service = service,
            Name = text.Name,
            Provider = text.Provider,
            Status = latest?.Status,
            StatusText = SystemHealthTexts.ForStatus(latest?.Status),
            ResponseMs = hasResponse ? latest!.ResponseMs : null,
            DownSince = HealthHistoryCalculator.DownSince(samples),
            UptimePercent = HealthHistoryCalculator.UptimePercent(samples, now),
            Cells = HealthHistoryCalculator.BuildCells(samples, historyStart, now)
        };
    }

    private static int SortOrder(ServiceHealthStatus? status)
    {
        return status switch
        {
            ServiceHealthStatus.Down => 0,
            ServiceHealthStatus.Slow => 1,
            _ => 2
        };
    }

    // ---------- ÜSTTEKİ BANT ----------

    private static void FillOverall(SystemHealthResult result, DateTime now)
    {
        if (result.LastCheckedAt is null)
        {
            result.Level = SystemHealthLevel.Unknown;
            result.Title = "İlk kontrol yapılıyor";
            result.Detail = "Servislere uygulama açıldıktan yaklaşık 20 saniye sonra ilk kez bakılır.";
            return;
        }

        List<ServiceHealthResult> down = result.Services.Where(s => s.Status == ServiceHealthStatus.Down).ToList();
        if (down.Count > 0)
        {
            result.Level = SystemHealthLevel.Problem;
            result.Title = $"{down.Count} serviste sorun var";
            result.Detail = string.Join(" ", down.Select(s =>
                $"{SystemHealthTexts.FullName(s.Service)} {SystemHealthTexts.Since(now - (s.DownSince ?? now))} cevap vermiyor. {SystemHealthTexts.For(s.Service).Impact}"));
            return;
        }

        List<ServiceHealthResult> slow = result.Services.Where(s => s.Status == ServiceHealthStatus.Slow).ToList();
        if (slow.Count > 0)
        {
            result.Level = SystemHealthLevel.Slow;
            result.Title = $"{slow.Count} servis yavaş";
            result.Detail = $"Hepsi cevap veriyor. Yavaş olan: {string.Join(", ", slow.Select(s => SystemHealthTexts.FullName(s.Service)))}.";
            return;
        }

        int workingCount = result.Services.Count(s => s.Status == ServiceHealthStatus.Healthy);
        result.Level = SystemHealthLevel.Healthy;
        result.Title = "Her şey çalışıyor";
        result.Detail = $"{workingCount} servisin hepsi cevap veriyor.";
    }

    // ---------- ARKA PLAN İŞLERİ ----------

    private static BackgroundJobsResult ToJobsResult(BackgroundJobsSnapshot snapshot)
    {
        List<RecurringJobResult> jobs = snapshot.RecurringJobs
            .OrderBy(j => SystemHealthTexts.JobOrder(j.Id))
            .Select(j => new RecurringJobResult
            {
                Id = j.Id,
                Name = SystemHealthTexts.ForJob(j.Id).Name,
                Description = SystemHealthTexts.ForJob(j.Id).Description,
                LastRunAt = j.LastRunAt,
                Outcome = j.Outcome,
                OutcomeText = SystemHealthTexts.ForOutcome(j.Outcome),
                NextRunAt = j.NextRunAt
            })
            .ToList();

        List<string> failedNames = jobs
            .Where(j => j.Outcome is BackgroundJobOutcome.Failed or BackgroundJobOutcome.Retrying)
            .Select(j => j.Name)
            .ToList();

        return new BackgroundJobsResult
        {
            EnqueuedCount = snapshot.EnqueuedCount,
            FailedLast24Hours = snapshot.FailedLast24Hours,
            ProblemText = failedNames.Count == 0 ? null : $"Tamamlanamayan iş: {string.Join(", ", failedNames)}.",
            Jobs = jobs
        };
    }

    // ---------- SON 7 GÜNDE YAŞANANLAR ----------

    private static List<SystemHealthEventResult> BuildEvents(
        ILookup<MonitoredService, HealthSampleRow> byService,
        IReadOnlyList<HealthSampleRow> samples,
        IReadOnlyList<ServiceIncident> incidents,
        DateTime now)
    {
        var events = new List<SystemHealthEventResult>();

        foreach (ServiceIncident incident in incidents)
        {
            string name = SystemHealthTexts.FullName(incident.Service);
            events.Add(new SystemHealthEventResult
            {
                Kind = SystemHealthEventKind.Outage,
                Service = incident.Service,
                Title = incident.EndedAt is DateTime endedAt
                    ? $"{name} {SystemHealthTexts.Duration(endedAt - incident.StartedAt)} cevap vermedi"
                    : $"{name} cevap vermiyor",
                Detail = DescribeAlerts(incident),
                StartedAt = incident.StartedAt,
                EndedAt = incident.EndedAt
            });
        }

        foreach (IGrouping<MonitoredService, HealthSampleRow> service in byService)
        {
            string name = SystemHealthTexts.FullName(service.Key);
            string threshold = $"{SystemHealthRules.SlowThreshold(service.Key).TotalSeconds:0} saniyeyi";

            foreach ((DateTime start, DateTime? end) in HealthHistoryCalculator.SlowPeriods(service.ToList()))
            {
                events.Add(new SystemHealthEventResult
                {
                    Kind = SystemHealthEventKind.Slow,
                    Service = service.Key,
                    Title = end is null
                        ? $"{name} yavaş"
                        : $"{name} {SystemHealthTexts.Duration(end.Value - start)} yavaştı",
                    Detail = $"Cevap süresi {threshold} geçti.",
                    StartedAt = start,
                    EndedAt = end
                });
            }
        }

        foreach ((DateTime start, DateTime end) in HealthHistoryCalculator.Gaps(samples))
        {
            events.Add(new SystemHealthEventResult
            {
                Kind = SystemHealthEventKind.NoData,
                Service = MonitoredService.Api,
                Title = $"API {SystemHealthTexts.Duration(end - start)} kapalıydı",
                Detail = "API kapalıyken kontrol yapılamaz.",
                StartedAt = start,
                EndedAt = end
            });
        }

        return events.OrderByDescending(e => e.StartedAt).Take(SystemHealthRules.MaxEvents).ToList();
    }

    private static string DescribeAlerts(ServiceIncident incident)
    {
        if (incident.RecoverySentAt is not null)
        {
            return "Kesinti ve düzelme için size e-posta gönderildi.";
        }

        return incident.AlertSentAt is not null ? "Size e-posta gönderildi." : "E-posta gönderilemedi.";
    }
}