using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Jobs;

// Hangfire gece işi: her gece 01:00 (Türkiye). Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
// Askıda olmayan her şirket için (SubscriptionRules):
//   - Ek süre de bittiyse otomatik askıya alır (neden "Abonelik süresi doldu", kayıtta "Atria (otomatik)").
//   - Bitişe 7 gün (ilk) ya da 1 gün (son) kaldıysa müdürlere e-posta ve bildirim, uygulama sahibine bildirim.
//     Gönderildiği şirkete yazılır, tekrar gitmez.
// İş bir gece çalışmazsa ertesi gece kaçanı yapar. İki kez çalışsa da aynı uyarı iki kez gitmez.
public class CompanySubscriptionJob(
    IRepository<Company> companyRepository,
    ICompanyAdminStore companyAdminStore,
    CompanySuspensionService suspensionService,
    IEmailQueue emailQueue,
    NotificationSender notifications,
    OwnerNotificationSender ownerNotifications,
    IUnitOfWork unitOfWork,
    ILogger<CompanySubscriptionJob> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        List<Company> companies = await companyRepository.GetWhereAsync(c => c.Status != CompanyStatus.Suspended);

        int failedCount = 0;
        foreach (Company company in companies)
        {
            // Bir şirketteki hata diğerlerini durdurmasın
            try
            {
                await CheckAsync(company, today, cancellationToken);
            }
            catch (Exception exception)
            {
                failedCount++;
                logger.LogError(exception, "Abonelik kontrolü yapılamadı. Şirket: {CompanyId}", company.Id);
            }
        }

        // Hata olduysa iş başarısız sayılır, Hangfire tekrar dener (gönderilmiş uyarılar ve askıdakiler atlanır)
        if (failedCount > 0)
        {
            throw new InvalidOperationException($"{failedCount} şirkette abonelik kontrolü yapılamadı. Ayrıntı logda.");
        }
    }

    private async Task CheckAsync(Company company, DateOnly today, CancellationToken cancellationToken)
    {
        if (SubscriptionRules.IsPastGrace(company.SubscriptionEndDate, today))
        {
            await suspensionService.SuspendAsync(company, CompanySuspensionReason.SubscriptionExpired, null, byPlatform: false, cancellationToken);
            logger.LogInformation("Abonelik süresi doldu, şirket askıya alındı: {CompanyName}", company.Name);
            return;
        }

        int? warning = SubscriptionRules.DueWarning(company, today);
        if (warning is null)
        {
            return;
        }

        IReadOnlyList<UserContactRow> managers = await companyAdminStore.GetManagerContactsAsync(company.Id, cancellationToken);

        // Önce şirkete "gönderildi" yazılır, sonra kuyruğa: kayıt yazılamazsa e-posta da gitmez (iki kez gitmesin)
        company.ExpiryWarningEndDate = company.SubscriptionEndDate;
        company.ExpiryWarningDaysLeft = warning;
        companyRepository.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        int daysLeft = SubscriptionRules.DaysLeft(company.SubscriptionEndDate, today);
        string whenText = daysLeft switch
        {
            0 => "bugün",
            1 => "yarın",
            _ => $"{daysLeft} gün sonra"
        };

        bool isTrial = company.Plan == SubscriptionPlan.Trial;
        await ownerNotifications.SendAsync(NotificationKind.OwnerSubscriptionEnding,
            OwnerNotificationTexts.SubscriptionEnding(company.Name, isTrial, whenText, company.SubscriptionEndDate), company.Id);

        foreach (UserContactRow manager in managers)
        {
            await notifications.SendAsync(company.Id, manager.Id, NotificationKind.SubscriptionEnding,
                ManagementNotificationTexts.SubscriptionEnding(isTrial, whenText, company.SubscriptionEndDate));
            var email = new SubscriptionExpiringEmail(
                ToEmail: manager.Email,
                ToName: manager.FullName,
                CompanyName: company.Name,
                IsTrial: isTrial,
                PlanText: DisplayNames.ForSubscriptionPlan(company.Plan),
                WhenText: whenText,
                EndDateText: company.SubscriptionEndDate.ToString("d MMMM yyyy", Turkish),
                SuspendsOnText: SubscriptionRules.SuspendsOn(company.SubscriptionEndDate).ToString("d MMMM yyyy", Turkish));

            emailQueue.Enqueue(service => service.SendSubscriptionExpiringAsync(email, CancellationToken.None));
        }

        logger.LogInformation("Abonelik uyarısı ({DaysLeft} gün kala) gönderildi: {CompanyName}, {Count} müdür",
            daysLeft, company.Name, managers.Count);
    }
}