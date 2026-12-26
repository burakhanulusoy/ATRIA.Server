using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.UnitTests.Companies;

// Abonelik ne zaman uyarılır, ne zaman askıya alınır? Örnek hep aynı: bitiş 10 Ocak 2027.
public class SubscriptionRulesTests
{
    private static readonly DateOnly EndDate = January(10);

    [Theory]
    [InlineData(2, null)]    // 8 gün var: erken
    [InlineData(3, 7)]       // İlk uyarı
    [InlineData(9, 1)]       // Son uyarı
    [InlineData(10, 1)]      // Son gün; dünkü gönderilemediyse bugün gider
    [InlineData(11, null)]   // Bitti: e-posta değil, uygulamada uyarı bandı
    public void DueWarning_DependsOnDaysLeft(int today, int? expected)
    {
        var company = new Company { SubscriptionEndDate = EndDate };

        Assert.Equal(expected, SubscriptionRules.DueWarning(company, January(today)));
    }

    [Fact]
    public void SentWarning_IsNotSentAgain()
    {
        var company = new Company { SubscriptionEndDate = EndDate, ExpiryWarningEndDate = EndDate, ExpiryWarningDaysLeft = 7 };

        Assert.Null(SubscriptionRules.DueWarning(company, January(4)));
        Assert.Equal(1, SubscriptionRules.DueWarning(company, January(9)));   // Son uyarı ayrı, o yine gider
    }

    [Fact]
    public void RenewedSubscription_GetsNewWarnings()
    {
        // Uyarı eski bitiş tarihi için gitmişti; abonelik uzatıldı, yeni tarih yaklaşınca baştan uyarılır
        var company = new Company { SubscriptionEndDate = EndDate, ExpiryWarningEndDate = January(1), ExpiryWarningDaysLeft = 1 };

        Assert.Equal(7, SubscriptionRules.DueWarning(company, January(5)));
    }

    [Theory]
    [InlineData(17, false)]   // Ek sürenin son günü
    [InlineData(18, true)]
    public void GracePeriod_LastsSevenDays(int today, bool isPastGrace)
    {
        Assert.Equal(isPastGrace, SubscriptionRules.IsPastGrace(EndDate, January(today)));
    }

    [Theory]
    [InlineData(CompanyStatus.Active, 1, CompanyDisplayStatus.Active)]
    [InlineData(CompanyStatus.Active, 5, CompanyDisplayStatus.Expiring)]
    [InlineData(CompanyStatus.Active, 12, CompanyDisplayStatus.InGrace)]
    [InlineData(CompanyStatus.Setup, 5, CompanyDisplayStatus.Setup)]
    [InlineData(CompanyStatus.Suspended, 1, CompanyDisplayStatus.Suspended)]
    public void CompanyBadge_FollowsStatusAndDate(CompanyStatus status, int today, CompanyDisplayStatus expected)
    {
        CompanyState state = CompanyStateCalculator.Describe(status, SubscriptionPlan.Standard, EndDate, January(today));

        Assert.Equal(expected, state.Status);
    }

    private static DateOnly January(int day)
    {
        return new DateOnly(2027, 1, day);
    }
}