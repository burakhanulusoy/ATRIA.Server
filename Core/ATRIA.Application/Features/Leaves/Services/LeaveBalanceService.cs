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
//
// Tek kişi: GetAsync. Birden çok kişi (izin defteri): GetManyAsync, aynı hesap, veri kişi başına değil toplu okunur
// (temizlik adımı, 19 Aralık 2026). Hesabın kendisi tek yerde: Calculate.
public class LeaveBalanceService(
    UserManager<AppUser> userManager,
    IUserReadService userReadService,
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

        // Devir zincirinin başladığı yıl: kişinin Atria'ya eklendiği yıl (Türkiye saatiyle)
        AppUser? user = await userManager.FindByIdAsync(userId.ToString());
        int firstYear = FirstYear(user?.CreatedAt, year);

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
        var entitlementChanges = await entitlementChangeRepository.GetWhereAsync(c => c.UserId == userId);

        // Bugünkü hak: kişiye özel; profil yoksa şirketin varsayılanı
        int currentEntitlement = profile?.AnnualLeaveDays ?? company.DefaultAnnualLeaveDays;

        return Calculate(company, year, firstYear, currentEntitlement, requests, adjustments, entitlementChanges);
    }

    // Birden çok kişinin bakiyesi (izin defterinin toplu PDF'i ve Excel'i). GetAsync ile AYNI sonuç; veri toplu okunur:
    // kişi sayısından bağımsız 6 sorgu. Sonuçta her kişi var (kaydı olmayan kişi de şirketin varsayılanıyla).
    public async Task<IReadOnlyDictionary<Guid, LeaveBalanceResult>> GetManyAsync(IReadOnlyCollection<Guid> userIds, Guid companyId, int year)
    {
        var results = new Dictionary<Guid, LeaveBalanceResult>();
        if (userIds.Count == 0)
        {
            return results;
        }

        List<Guid> ids = userIds.Distinct().ToList();
        Company company = (await companyRepository.GetByIdAsync(companyId))!;

        Dictionary<Guid, int> entitlements = (await profileRepository.GetWhereAsync(p => ids.Contains(p.UserId)))
            .ToDictionary(p => p.UserId, p => p.AnnualLeaveDays);

        IReadOnlyDictionary<Guid, DateTime> createdAt = await userReadService.GetCreatedAtAsync(ids);
        Dictionary<Guid, int> firstYears = ids.ToDictionary(
            id => id,
            id => FirstYear(createdAt.TryGetValue(id, out DateTime created) ? created : null, year));

        // En eski zincirin başından istenen yılın sonuna kadar herkesin verisi tek seferde
        int earliestYear = firstYears.Values.Min();
        var start = new DateOnly(earliestYear, 1, 1);
        var end = new DateOnly(year, 12, 31);

        ILookup<Guid, LeaveRequest> requests = (await leaveRepository.GetWhereAsync(l =>
                ids.Contains(l.UserId)
                && l.StartDate >= start && l.StartDate <= end
                && (l.Type == LeaveType.Annual || l.Type == LeaveType.Excuse)
                && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources)))
            .ToLookup(l => l.UserId);

        ILookup<Guid, LeaveBalanceAdjustment> adjustments = (await adjustmentRepository.GetWhereAsync(a =>
                ids.Contains(a.UserId) && a.Year >= earliestYear && a.Year <= year))
            .ToLookup(a => a.UserId);

        ILookup<Guid, LeaveEntitlementChange> entitlementChanges = (await entitlementChangeRepository.GetWhereAsync(c =>
                ids.Contains(c.UserId)))
            .ToLookup(c => c.UserId);

        foreach (Guid id in ids)
        {
            int firstYear = firstYears[id];
            int currentEntitlement = entitlements.TryGetValue(id, out int days) ? days : company.DefaultAnnualLeaveDays;

            // Kişinin zinciri kendi ilk yılından başlar: daha eski düzeltmeler (olmamalı) tek kişilik hesaptaki gibi sayılmaz
            List<LeaveBalanceAdjustment> personAdjustments = adjustments[id].Where(a => a.Year >= firstYear).ToList();
            List<LeaveRequest> personRequests = requests[id].Where(l => l.StartDate.Year >= firstYear).ToList();

            results[id] = Calculate(company, year, firstYear, currentEntitlement, personRequests, personAdjustments, entitlementChanges[id]);
        }

        return results;
    }

    // Devir zincirinin ilk yılı: kişinin Atria'ya eklendiği yıl (Türkiye saatiyle); bilinmiyorsa istenen yıl
    private static int FirstYear(DateTime? createdAt, int year)
    {
        return createdAt is DateTime created ? Math.Min(year, AppTimeZone.ToTurkeyTime(created).Year) : year;
    }

    // Bakiye hesabı (tek kişi ve toplu aynı yerden). requests ve adjustments zincirin ilk yılından istenen yıla kadar.
    // internal: testler veritabanı olmadan doğrudan çağırabilsin (ATRIA.UnitTests).
    internal static LeaveBalanceResult Calculate(
        Company company,
        int year,
        int firstYear,
        int currentEntitlement,
        IReadOnlyCollection<LeaveRequest> requests,
        IReadOnlyCollection<LeaveBalanceAdjustment> adjustments,
        IEnumerable<LeaveEntitlementChange> entitlementChangesSource)
    {
        List<LeaveEntitlementChange> entitlementChanges = entitlementChangesSource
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