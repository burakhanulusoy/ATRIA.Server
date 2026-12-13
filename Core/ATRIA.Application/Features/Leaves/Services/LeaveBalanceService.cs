using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Services;

// Bakiye hesabı TEK yerde: talep oluşturma, "İzinlerim", İK ekranı ve bakiye düzeltmesi aynı sonucu görür.
//
// Yıllık izin:  Kalan = o yılın hakkı + geçen yıldan devir + düzeltmeler − kullanılan (onaylı)
// Devir:        Bir yılın kalanı ertesi yıla KENDİLİĞİNDEN geçer (Türkiye'de kullanılmayan izin yanmaz).
//               Veritabanına yazılmaz, her seferinde hesaplanır: eski bir izin iptal edilirse devir de düzelir.
//               Zincir, kişinin Atria'ya eklendiği yıldan başlar; öncesi "açılış bakiyesi" düzeltmesiyle girilir.
// Yıl hakkı:    Hak değişiklikleri kayıtlı (LeaveEntitlementChange); her yıl O YIL geçerli olan hakla hesaplanır.
// Mazeret:      Sadece o yıl; devretmez (yasal yıllık izin değil, şirketin verdiği yıllık sınır).
public class LeaveBalanceService(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveBalanceAdjustment> adjustmentRepository,
    IRepository<LeaveEntitlementChange> entitlementChangeRepository,
    IRepository<EmployeeProfile> profileRepository,
    IRepository<Company> companyRepository)
{
    public async Task<LeaveBalanceResult> GetAsync(Guid userId, Guid companyId, int year)
    {
        Company company = (await companyRepository.GetByIdAsync(companyId))!;
        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == userId);

        // Bugünkü hak: kişiye özel; profil yoksa şirketin varsayılanı
        int currentEntitlement = profile?.AnnualLeaveDays ?? company.DefaultAnnualLeaveDays;

        // Devir zincirinin başladığı yıl: kişinin Atria'ya eklendiği yıl (Türkiye saatiyle)
        AppUser? user = await userManager.FindByIdAsync(userId.ToString());
        int firstYear = user is null ? year : Math.Min(year, AppTimeZone.ToTurkeyTime(user.CreatedAt).Year);

        // ---------- VERİ: zincirin bütün yılları, 3 sorguda ----------
        var start = new DateOnly(firstYear, 1, 1);
        var end = new DateOnly(year, 12, 31);

        // Yıllık ve mazeret talepleri (reddedilen ve iptal edilenler sayılmaz).
        // Bu iki tür yılı aşamaz (validator), bu yüzden başlangıç tarihinin yılı talebin yılıdır.
        var requests = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && l.StartDate >= start && l.StartDate <= end
            && (l.Type == LeaveType.Annual || l.Type == LeaveType.Excuse)
            && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        var adjustments = await adjustmentRepository.GetWhereAsync(a => a.UserId == userId && a.Year >= firstYear && a.Year <= year);

        var entitlementChanges = (await entitlementChangeRepository.GetWhereAsync(c => c.UserId == userId))
            .OrderBy(c => c.EffectiveYear)
            .ThenBy(c => c.CreatedAt)
            .ToList();

        // ---------- DEVİR: ilk yıldan istenen yıla kadar her yılın kalanı ertesi yıla geçer ----------
        decimal carriedOver = 0;

        for (int y = firstYear; y < year; y++)
        {
            decimal yearEntitlement = GetEntitlementForYear(y, currentEntitlement, entitlementChanges);
            decimal yearAdjustments = adjustments.Where(a => a.Year == y).Sum(a => a.Days);
            decimal yearUsed = SumDays(requests, y, LeaveType.Annual, approved: true);

            carriedOver = yearEntitlement + carriedOver + yearAdjustments - yearUsed;
        }

        // ---------- İSTENEN YIL ----------
        decimal entitlement = GetEntitlementForYear(year, currentEntitlement, entitlementChanges);
        decimal adjustmentTotal = adjustments.Where(a => a.Year == year).Sum(a => a.Days);
        decimal annualUsed = SumDays(requests, year, LeaveType.Annual, approved: true);
        decimal annualPending = SumDays(requests, year, LeaveType.Annual, approved: false);
        decimal excuseUsed = SumDays(requests, year, LeaveType.Excuse, approved: true);
        decimal excusePending = SumDays(requests, year, LeaveType.Excuse, approved: false);

        decimal remaining = entitlement + carriedOver + adjustmentTotal - annualUsed;

        // Kullanılan gün ÖNCE devirden düşer (eski hak önce tükenir)
        decimal usedFromCarryOver = Math.Min(Math.Max(carriedOver, 0), annualUsed);

        return new LeaveBalanceResult
        {
            Year = year,
            Entitlement = entitlement,
            CarriedOver = carriedOver,
            CarriedOverRemaining = carriedOver - usedFromCarryOver,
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

    // Bir yılda geçerli olan hak. Kural: o yıldan SONRA yürürlüğe giren ilk değişikliğin ESKİ değeri;
    // böyle bir değişiklik yoksa bugünkü değer. Örnek: 2027'den itibaren 14 → 20 → 2026 için 14, 2027 için 20.
    private static int GetEntitlementForYear(int year, int currentEntitlement, List<LeaveEntitlementChange> changes)
    {
        LeaveEntitlementChange? laterChange = changes.FirstOrDefault(c => c.EffectiveYear > year);

        if (laterChange is null)
        {
            return currentEntitlement;
        }

        return laterChange.OldDays;
    }

    // approved: true -> onaylı toplamı, false -> onay bekleyen toplamı
    private static decimal SumDays(IEnumerable<LeaveRequest> requests, int year, LeaveType type, bool approved)
    {
        return requests
            .Where(l => l.StartDate.Year == year && l.Type == type
                        && (approved ? l.Status == LeaveStatus.Approved : l.Status != LeaveStatus.Approved))
            .Sum(l => l.Days);
    }
}