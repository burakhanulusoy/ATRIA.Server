using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Services;

// Bakiye hesabı TEK yerde: talep oluşturma, "İzinlerim" ekranı ve ileride İK ekranı aynı sonucu görür.
public class LeaveBalanceService(
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveBalanceAdjustment> adjustmentRepository,
    IRepository<EmployeeProfile> profileRepository,
    IRepository<Company> companyRepository)
{
    public async Task<LeaveBalanceResult> GetAsync(Guid userId, Guid companyId, int year)
    {
        Company company = (await companyRepository.GetByIdAsync(companyId))!;
        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == userId);

        // Kişiye özel hak; profil yoksa şirketin varsayılanı
        decimal entitlement = profile?.AnnualLeaveDays ?? company.DefaultAnnualLeaveDays;

        var start = new DateOnly(year, 1, 1);
        var end = new DateOnly(year, 12, 31);

        // O yılın yıllık ve mazeret talepleri (reddedilen ve iptal edilenler sayılmaz).
        // Bu iki tür yılı aşamadığı için başlangıç tarihine bakmak yeterli.
        var requests = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && l.StartDate >= start && l.StartDate <= end
            && (l.Type == LeaveType.Annual || l.Type == LeaveType.Excuse)
            && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        var adjustments = await adjustmentRepository.GetWhereAsync(a => a.UserId == userId && a.Year == year);

        decimal adjustmentTotal = adjustments.Sum(a => a.Days);
        decimal annualUsed = SumDays(requests, LeaveType.Annual, approved: true);
        decimal annualPending = SumDays(requests, LeaveType.Annual, approved: false);
        decimal excuseUsed = SumDays(requests, LeaveType.Excuse, approved: true);
        decimal excusePending = SumDays(requests, LeaveType.Excuse, approved: false);

        decimal remaining = entitlement + adjustmentTotal - annualUsed;

        return new LeaveBalanceResult
        {
            Year = year,
            Entitlement = entitlement,
            Adjustments = adjustmentTotal,
            Used = annualUsed,
            Pending = annualPending,
            Remaining = remaining,
            Available = remaining - annualPending,
            ExcuseLimit = company.ExcuseLeaveDaysPerYear,
            ExcuseUsed = excuseUsed,
            ExcusePending = excusePending,
            ExcuseAvailable = company.ExcuseLeaveDaysPerYear - excuseUsed - excusePending
        };
    }

    // approved: true -> onaylı toplamı, false -> onay bekleyen toplamı
    private static decimal SumDays(IEnumerable<LeaveRequest> requests, LeaveType type, bool approved)
    {
        return requests
            .Where(l => l.Type == type && (approved ? l.Status == LeaveStatus.Approved : l.Status != LeaveStatus.Approved))
            .Sum(l => l.Days);
    }
}