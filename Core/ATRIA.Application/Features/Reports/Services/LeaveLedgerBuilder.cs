using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Services;

// Yıllık izin defteri (Raporlar 5. adım). Kararlar: proje notları, "İzin defteri kararları (16 Aralık 2026)".
// Sadece yıllık izin; hastalık ve mazeret girmez (KVKK). Bakiye LeaveBalanceService'ten: İzinlerim ve İK ekranıyla aynı;
// toplu defterde herkesin bakiyesi tek seferde okunur (GetManyAsync).
public class LeaveLedgerBuilder(
    IReportReadService reportReadService,
    LeaveBalanceService balanceService,
    ReportPreparer preparer,
    CompanyLogoLoader logoLoader)
{
    // people: defteri çıkacak kişiler (yetki ve yıl kontrolü çağıranda)
    public async Task<LeaveLedgerDocument> BuildAsync(
        Company company, IReadOnlyList<LedgerPersonRow> people, int year, string scopeName, CancellationToken cancellationToken = default)
    {
        List<Guid> userIds = people.Select(p => p.UserId).ToList();
        ILookup<Guid, LedgerLeaveRow> leaves = (await reportReadService.GetLedgerLeavesAsync(company.Id, userIds, year, cancellationToken))
            .ToLookup(l => l.UserId);
        ILookup<Guid, LedgerAdjustmentRow> adjustments = (await reportReadService.GetLedgerAdjustmentsAsync(company.Id, userIds, year, cancellationToken))
            .ToLookup(a => a.UserId);

        // Bakiyeler: kişi başına sorgu değil, herkes birlikte
        IReadOnlyDictionary<Guid, LeaveBalanceResult> balances = await balanceService.GetManyAsync(userIds, company.Id, year);
        // İşe dönüş günü için tatiller (yıl sonundaki izin ertesi yıla dönebilir)
        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(
            company.Id, new DateOnly(year, 1, 1), new DateOnly(year + 1, 1, 31), cancellationToken);

        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);
        var persons = new List<LeaveLedgerPerson>();

        foreach (LedgerPersonRow person in people)
        {
            LeaveBalanceResult balance = balances[person.UserId];


            persons.Add(new LeaveLedgerPerson(
                person.FullName,
                person.Title,
                person.DepartmentName,
                Mask(person.NationalId),
                person.EmploymentStartDate,
                ServiceLength(person.EmploymentStartDate, DateOnly.FromDateTime(generatedAt)),
                person.Status == AccountStatus.Closed,
                balance.Entitlement,
                balance.CarriedOver,
                balance.Adjustments,
                balance.Used,
                balance.Pending,
                balance.Remaining,
                adjustments[person.UserId]
                    .Select(a => new LeaveLedgerAdjustment(
                        DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(a.CreatedAt)), a.Days, a.Reason, a.AdjustedByName))
                    .ToList(),
                leaves[person.UserId]
                    .Select(l => new LeaveLedgerEntry(
                        l.StartDate,
                        l.EndDate,
                        ReturnDate(company, holidays, l),
                        l.HalfDay == HalfDayPart.Morning,
                        l.Days,
                        l.HalfDay switch { HalfDayPart.Morning => "sabah", HalfDayPart.Afternoon => "öğleden sonra", _ => null },
                        l.ApprovedAt is DateTime approvedAt ? AppTimeZone.ToTurkeyTime(approvedAt) : null,
                        l.ApprovedBy))
                    .ToList()));
        }

        return new LeaveLedgerDocument(
            company.Name,
            await logoLoader.LoadEmbeddableAsync(company, cancellationToken),
            generatedAt,
            await preparer.GetPreparedByAsync(company.Id, cancellationToken),
            year,
            scopeName,
            persons);
    }

    // İşe dönüş: sabah yarım gün izinde aynı gün öğleden sonra; diğerlerinde bitişten sonraki ilk iş günü
    private static DateOnly ReturnDate(Company company, IReadOnlyDictionary<DateOnly, HolidayDay> holidays, LedgerLeaveRow leave)
    {
        if (leave.HalfDay == HalfDayPart.Morning)
        {
            return leave.StartDate;
        }

        DateOnly day = leave.EndDate.AddDays(1);
        for (int i = 0; i < 30 && !ReportWorkDayRules.ForCompany(company, day, holidays.GetValueOrDefault(day)).IsWorkDay; i++)
        {
            day = day.AddDays(1);
        }

        return day;
    }

    // "12345678901" -> "*******8901" (KVKK: belge kişiyi belirlesin, tam numara dolaşmasın)
    private static string? Mask(string? nationalId)
    {
        if (string.IsNullOrWhiteSpace(nationalId) || nationalId.Length < 4)
        {
            return null;
        }

        return new string('*', nationalId.Length - 4) + nationalId[^4..];
    }

    // İşe girişten belge tarihine: "3 yıl 2 ay", "5 ay", "1 aydan az"
    private static string? ServiceLength(DateOnly? start, DateOnly today)
    {
        if (start is not DateOnly from || from > today)
        {
            return null;
        }

        int months = (today.Year - from.Year) * 12 + today.Month - from.Month - (today.Day < from.Day ? 1 : 0);
        int years = months / 12;
        int rest = months % 12;

        return (years, rest) switch
        {
            (0, 0) => "1 aydan az",
            (0, _) => $"{rest} ay",
            (_, 0) => $"{years} yıl",
            _ => $"{years} yıl {rest} ay"
        };
    }
}