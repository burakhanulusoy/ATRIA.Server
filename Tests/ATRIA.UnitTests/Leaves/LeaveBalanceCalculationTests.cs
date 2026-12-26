using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.UnitTests.Leaves;

// Yıllık izin bakiyesi: hak + geçen yıldan devir + düzeltme - kullanılan.
// Yanlış çıkarsa çalışanın hakkı yenir ya da şirket fazla izin verir; bu yüzden en çok burası test edilir.
public class LeaveBalanceCalculationTests
{
    private const int Entitlement = 14;

    [Fact]
    public void ApprovedLeave_ReducesRemaining_PendingReducesOnlyAvailable()
    {
        LeaveBalanceResult balance = Calculate(firstYear: 2026, requests:
        [
            Leave(2026, days: 5, LeaveStatus.Approved),
            Leave(2026, days: 2, LeaveStatus.PendingManager)
        ]);

        Assert.Equal(9m, balance.Remaining);    // 14 - 5
        Assert.Equal(7m, balance.Available);    // Bekleyen 2 gün de ayrılmış sayılır
    }

    [Fact]
    public void UnusedDays_CarryOverToNextYear()
    {
        // 2025'te 14 günün 10'u kullanıldı: 4 gün 2026'ya geçer
        LeaveBalanceResult balance = Calculate(firstYear: 2025, requests: [Leave(2025, days: 10, LeaveStatus.Approved)]);

        Assert.Equal(4m, balance.CarriedOver);
        Assert.Equal(18m, balance.Remaining);
    }

    [Fact]
    public void CarriedOverDays_AreUsedFirst()
    {
        LeaveBalanceResult balance = Calculate(firstYear: 2025, requests:
        [
            Leave(2025, days: 10, LeaveStatus.Approved),
            Leave(2026, days: 3, LeaveStatus.Approved)
        ]);

        Assert.Equal(1m, balance.CarriedOverRemaining);   // Devreden 4 günün 3'ü gitti
        Assert.Equal(15m, balance.Remaining);
    }

    [Fact]
    public void EntitlementIncrease_DoesNotChangePastYears()
    {
        // Hak 2026'dan itibaren 14'ten 20'ye çıktı. 2025 yine 14 sayılmalı.
        var change = new LeaveEntitlementChange { OldDays = 14, NewDays = 20, EffectiveYear = 2026 };

        LeaveBalanceResult balance = Calculate(firstYear: 2025, currentEntitlement: 20, changes: [change]);

        Assert.Equal(14m, balance.CarriedOver);
        Assert.Equal(20m, balance.Entitlement);
        Assert.Equal(34m, balance.Remaining);
    }

    [Theory]
    [InlineData(3, 17)]
    [InlineData(-1, 13)]
    public void Adjustment_ChangesRemaining(int adjustmentDays, int expectedRemaining)
    {
        var adjustment = new LeaveBalanceAdjustment { Year = 2026, Days = adjustmentDays };

        LeaveBalanceResult balance = Calculate(firstYear: 2026, adjustments: [adjustment]);

        Assert.Equal((decimal)expectedRemaining, balance.Remaining);
    }

    [Fact]
    public void ExcuseLeave_DoesNotCarryOver_AndDoesNotTouchAnnualLeave()
    {
        LeaveBalanceResult balance = Calculate(firstYear: 2025, requests:
        [
            Leave(2025, days: 4, LeaveStatus.Approved, LeaveType.Excuse),
            Leave(2026, days: 1, LeaveStatus.Approved, LeaveType.Excuse)
        ]);

        Assert.Equal(4m, balance.ExcuseAvailable);   // Yıllık sınır 5, bu yıl 1 kullanıldı; geçen yılki 4 gün sayılmaz
        Assert.Equal(28m, balance.Remaining);        // Yıllık izin hiç kullanılmadı: 14 + 14
    }

    // Hep 2026'nın bakiyesi sorulur; testler sadece farklı olan kısmı yazar
    private static LeaveBalanceResult Calculate(
        int firstYear,
        int currentEntitlement = Entitlement,
        LeaveRequest[]? requests = null,
        LeaveBalanceAdjustment[]? adjustments = null,
        LeaveEntitlementChange[]? changes = null)
    {
        var company = new Company { ExcuseLeaveDaysPerYear = 5 };

        return LeaveBalanceService.Calculate(
            company, 2026, firstYear, currentEntitlement, requests ?? [], adjustments ?? [], changes ?? []);
    }

    private static LeaveRequest Leave(int year, decimal days, LeaveStatus status, LeaveType type = LeaveType.Annual)
    {
        return new LeaveRequest { StartDate = new DateOnly(year, 6, 1), Days = days, Status = status, Type = type };
    }
}