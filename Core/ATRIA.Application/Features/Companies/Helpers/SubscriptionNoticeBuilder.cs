using ATRIA.Application.Features.Companies.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Helpers;

// Giriş cevabındaki abonelik uyarısı (O2): bitişe 7 gün ya da daha az kaldıysa SADECE müdüre,
// süresi dolup ek süredeyse HERKESE. Askıdaki şirkette kimse giremediği için uyarı da yok.
public static class SubscriptionNoticeBuilder
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static SubscriptionNotice? Build(Company company, IEnumerable<string> roles, DateOnly today)
    {
        if (company.Status == CompanyStatus.Suspended)
        {
            return null;
        }

        int daysLeft = SubscriptionRules.DaysLeft(company.SubscriptionEndDate, today);
        DateOnly suspendsOn = SubscriptionRules.SuspendsOn(company.SubscriptionEndDate);
        bool isManager = roles.Contains(RoleNames.Manager);

        string endText = company.SubscriptionEndDate.ToString("d MMMM yyyy", Turkish);
        string suspendsText = suspendsOn.ToString("d MMMM yyyy", Turkish);

        if (daysLeft < 0)
        {
            string whatToDo = isManager ? "Atria ile iletişime geçin." : "Yöneticinizle görüşün.";
            string message = $"Şirketinizin Atria aboneliği {endText} tarihinde sona erdi. Yenilenmezse hesap {suspendsText} tarihinde askıya alınacak. {whatToDo}";
            return new SubscriptionNotice(SubscriptionNoticeKind.Grace, company.SubscriptionEndDate, daysLeft, suspendsOn, message);
        }

        if (daysLeft <= SubscriptionRules.FirstWarningDays && isManager)
        {
            string subject = company.Plan == SubscriptionPlan.Trial ? "Deneme süreniz" : "Aboneliğiniz";
            string when = daysLeft switch
            {
                0 => "bugün",
                1 => "yarın",
                _ => $"{daysLeft} gün sonra"
            };

            string message = $"{subject} {when} ({endText}) bitiyor. Devam etmek için Atria ile iletişime geçin.";
            return new SubscriptionNotice(SubscriptionNoticeKind.Expiring, company.SubscriptionEndDate, daysLeft, suspendsOn, message);
        }

        return null;
    }
}