using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Reports.Jobs;

// Hangfire gece işi: her gece 00:30'da (Türkiye) çalışır (kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs).
// Her şirket için:
//   1) Özetlenmemiş günleri özetler: normalde sadece dün. Sunucu kapalı kaldıysa kaçan günleri de (en fazla 31 gün
//      geriye). Nereye kadar özetlendiği Company.ActivitySummarizedThrough'da. İlk çalışmada şirketin ilk aktiflik
//      kaydının gününden başlar (modül açılmadan önceye gidilmez).
//   2) Saklama süresi dolan ham kayıtları ve özetleri GERÇEKTEN siler (şirketin rapor ayarları; KVKK).
// Tekrar çalışması güvenli: aynı gün yeniden özetlenirse satırlar üzerine yazılır, silinen bir daha silinmez.
// Sorgular şirketi ELLE alır; şirket kapsamı (IBackgroundCompanyScope) gerekmez.
public class ActivitySummaryJob(
    IRepository<Company> companyRepository,
    IReportReadService reportReadService,
    IActivitySummaryStore summaryStore,
    ActivityDaySummarizer daySummarizer,
    ILogger<ActivitySummaryJob> logger)
{
    public const int MaxCatchUpDays = 31;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateOnly yesterday = today.AddDays(-1);

        // Askıdaki şirketler de dahil: temizlik onlarda da yapılmalı (KVKK)
        List<Company> companies = await companyRepository.GetAllAsync();
        int failedCount = 0;

        foreach (Company company in companies)
        {
            // Bir şirketteki hata diğer şirketleri durdurmasın
            try
            {
                await SummarizeMissingDaysAsync(company, yesterday, cancellationToken);
                await DeleteExpiredAsync(company, today, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount++;
                logger.LogError(exception, "Aktiflik özeti çıkarılamadı. Şirket: {CompanyId}", company.Id);
            }
        }

        // Hata olduysa işi başarısız say: Hangfire tekrar dener (özetlenmiş günler atlanır, güvenli)
        if (failedCount > 0)
        {
            throw new InvalidOperationException($"{failedCount} şirkette aktiflik özeti çıkarılamadı. Ayrıntı logda.");
        }
    }

    private async Task SummarizeMissingDaysAsync(Company company, DateOnly yesterday, CancellationToken cancellationToken)
    {
        DateOnly from;
        if (company.ActivitySummarizedThrough is DateOnly summarizedThrough)
        {
            from = summarizedThrough.AddDays(1);
        }
        else
        {
            // İlk çalışma: şirketin ilk aktiflik kaydının günü. Hiç kayıt yoksa özetlenecek bir şey yok.
            DateTime? firstActivityAt = await reportReadService.GetFirstActivityAtAsync(company.Id, cancellationToken);
            if (firstActivityAt is null)
            {
                await summaryStore.MarkSummarizedThroughAsync(company.Id, yesterday, cancellationToken);
                return;
            }

            from = DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(firstActivityAt.Value));
        }

        // En fazla 31 gün geriye
        DateOnly earliest = yesterday.AddDays(-(MaxCatchUpDays - 1));
        if (from < earliest)
        {
            from = earliest;
        }

        for (DateOnly date = from; date <= yesterday; date = date.AddDays(1))
        {
            int count = await daySummarizer.SummarizeAsync(company, date, cancellationToken);

            // Her günden sonra işaretlenir: iş yarıda kesilirse kaldığı günden devam eder
            await summaryStore.MarkSummarizedThroughAsync(company.Id, date, cancellationToken);

            logger.LogInformation("Aktiflik özeti: {CompanyName}, {Date}, {Count} kişi", company.Name, date, count);
        }
    }

    private async Task DeleteExpiredAsync(Company company, DateOnly today, CancellationToken cancellationToken)
    {
        DateTime eventsBeforeUtc = AppTimeZone.TurkeyDayStartUtc(today.AddDays(-company.ActivityRetentionDays));
        DateOnly summariesBefore = today.AddMonths(-company.DailySummaryRetentionMonths);

        (int events, int summaries) = await summaryStore.DeleteExpiredAsync(company.Id, eventsBeforeUtc, summariesBefore, cancellationToken);

        if (events > 0 || summaries > 0)
        {
            logger.LogInformation("Saklama temizliği: {CompanyName}, {Events} ham kayıt, {Summaries} özet silindi",
                company.Name, events, summaries);
        }
    }
}