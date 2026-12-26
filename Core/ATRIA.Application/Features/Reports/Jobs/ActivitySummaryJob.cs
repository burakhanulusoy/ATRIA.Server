using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ATRIA.Application.Features.Reports.Jobs;

// Hangfire gece işi: her gece 00:30'da (Türkiye) çalışır (kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs).
// Her şirket için:
//   1) Özetlenmemiş günleri özetler: normalde sadece dün. Sunucu kapalı kaldıysa kaçan günleri de (en fazla 31 gün
//      geriye). Nereye kadar özetlendiği Company.ActivitySummarizedThrough'da. İlk çalışmada şirketin ilk aktiflik
//      kaydının gününden başlar (modül açılmadan önceye gidilmez).
//   2) Saklama süresi dolan ham kayıtları ve özetleri GERÇEKTEN siler (şirketin rapor ayarları; KVKK).
//   3) Saklama süresi dolan işlem kayıtlarını siler; bir şey silindiyse bunu da işlem kaydına yazar.
// Şirketler bitince şirketsiz işlem kayıtlarını (yanlış şirket koduyla giriş denemesi) sabit 24 aya göre siler.
// En sonda 7 günden eski doğrulama kodlarını (Profilim P3), süresi 7 günden önce dolmuş güvenlik biletlerini (P4),
// güvenilen cihazları ve oturum anahtarlarını (refresh token) siler.
// Tekrar çalışması güvenli: aynı gün yeniden özetlenirse satırlar üzerine yazılır, silinen bir daha silinmez.
// Sorgular şirketi ELLE alır; şirket kapsamı (IBackgroundCompanyScope) gerekmez.
public class ActivitySummaryJob(
    IRepository<Company> companyRepository,
    IReportReadService reportReadService,
    IActivitySummaryStore summaryStore,
    ActivityDaySummarizer daySummarizer,
    IAuditLogStore auditLogStore,
    IAuditLog auditLog,
    IVerificationCodeStore verificationCodeStore,
    ISecurityTokenStore securityTokenStore,
    ITrustedDeviceStore trustedDeviceStore,
    ILogger<ActivitySummaryJob> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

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
                await DeleteExpiredAuditLogsAsync(company, today, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount++;
                logger.LogError(exception, "Aktiflik özeti çıkarılamadı. Şirket: {CompanyId}", company.Id);
            }
        }

        // Şirketsiz işlem kayıtları: hiçbir şirketin ayarı yok, süre sabit
        try
        {
            DateTime unownedBeforeUtc = AppTimeZone.TurkeyDayStartUtc(today.AddMonths(-ReportLimits.UnownedAuditLogRetentionMonths));
            int unowned = await auditLogStore.DeleteExpiredUnownedAsync(unownedBeforeUtc, cancellationToken);
            if (unowned > 0)
            {
                logger.LogInformation("Saklama temizliği: {Count} şirketsiz işlem kaydı silindi", unowned);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failedCount++;
            logger.LogError(exception, "Şirketsiz işlem kayıtları silinemedi.");
        }

        // Doğrulama kodları: şirketten bağımsız, 7 günden eskiler (günlük sınır 24 saate bakar; fazlası geriye bakmak için)
        try
        {
            DateTime codesBeforeUtc = DateTime.UtcNow.AddDays(-VerificationRules.RetentionDays);
            int codes = await verificationCodeStore.DeleteOlderThanAsync(codesBeforeUtc, cancellationToken);
            if (codes > 0)
            {
                logger.LogInformation("Saklama temizliği: {Count} doğrulama kodu silindi", codes);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failedCount++;
            logger.LogError(exception, "Eski doğrulama kodları silinemedi.");
        }


        // Güvenlik biletleri (şifre sıfırlama 10 dakika, P8 bağlantısı 7 gün): süresi 7 günden önce dolmuş olanlar
        try
        {
            DateTime ticketsBeforeUtc = DateTime.UtcNow.AddDays(-VerificationRules.RetentionDays);
            int tickets = await securityTokenStore.DeleteExpiredBeforeAsync(ticketsBeforeUtc, cancellationToken);
            if (tickets > 0)
            {
                logger.LogInformation("Saklama temizliği: {Count} güvenlik bileti silindi", tickets);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failedCount++;
            logger.LogError(exception, "Eski güvenlik biletleri silinemedi.");
        }

        // Oturum anahtarları: süresi 7 günden önce dolmuş olanlar (süresi dolan zaten kullanılamaz)
        try
        {
            DateTime sessionsBeforeUtc = DateTime.UtcNow.AddDays(-VerificationRules.RetentionDays);
            int sessions = await securityTokenStore.DeleteExpiredRefreshTokensAsync(sessionsBeforeUtc, cancellationToken);
            if (sessions > 0)
            {
                logger.LogInformation("Saklama temizliği: {Count} oturum anahtarı silindi", sessions);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failedCount++;
            logger.LogError(exception, "Eski oturum anahtarları silinemedi.");
        }


        // Güvenilen cihazlar: süresi 7 günden önce dolmuş ya da kaldırılmış olanlar
        try
        {
            DateTime devicesBeforeUtc = DateTime.UtcNow.AddDays(-VerificationRules.RetentionDays);
            int devices = await trustedDeviceStore.DeleteInactiveBeforeAsync(devicesBeforeUtc, cancellationToken);
            if (devices > 0)
            {
                logger.LogInformation("Saklama temizliği: {Count} güvenilen cihaz silindi", devices);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failedCount++;
            logger.LogError(exception, "Eski güvenilen cihazlar silinemedi.");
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

    // Saklama süresi dolan işlem kayıtları (şirketin rapor ayarı, varsayılan 24 ay). Gece işi tekrar çalışırsa
    // silinecek bir şey kalmadığı için ikinci kez kayıt yazılmaz.
    private async Task DeleteExpiredAuditLogsAsync(Company company, DateOnly today, CancellationToken cancellationToken)
    {
        DateOnly before = today.AddMonths(-company.AuditLogRetentionMonths);
        DateTime beforeUtc = AppTimeZone.TurkeyDayStartUtc(before);

        int deleted = await auditLogStore.DeleteExpiredAsync(company.Id, beforeUtc, cancellationToken);
        if (deleted == 0)
        {
            return;
        }

        logger.LogInformation("Saklama temizliği: {CompanyName}, {Count} işlem kaydı silindi", company.Name, deleted);

        // Müdür saklama süresinin işlediğini görsün. Gece işinde giriş yapan kimse yok: şirket elle, işlemi yapan "Atria (otomatik)".
        string beforeText = before.ToString("d MMMM yyyy", Turkish);
        await auditLog.AddAndSaveAsync(new AuditEntry
        {
            Event = AuditEvents.AuditLogsCleanedUp,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = "İşlem kayıtları",
            TargetDetail = company.Name,
            Summary = $"{deleted} kayıt, {beforeText} öncesi",
            Details =
            [
                new AuditLogDetail { Label = "Silinen kayıt", Value = deleted.ToString(Turkish) },
                new AuditLogDetail { Label = "Şu tarihten eski", Value = beforeText },
                new AuditLogDetail { Label = "Saklama süresi", Value = $"{company.AuditLogRetentionMonths} ay" }
            ],
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System
        }, cancellationToken);
    }
}