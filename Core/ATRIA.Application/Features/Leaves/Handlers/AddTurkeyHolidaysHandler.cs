using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class AddTurkeyHolidaysHandler(
    IRepository<CompanyHoliday> holidayRepository,
    IUnitOfWork unitOfWork,
        IAuditLog auditLog,
    ICurrentUserService currentUser) : IRequestHandler<AddTurkeyHolidaysCommand, BaseResult<AddedHolidaysResult>>
{
    public async Task<BaseResult<AddedHolidaysResult>> Handle(AddTurkeyHolidaysCommand request, CancellationToken cancellationToken)
    {
        var start = new DateOnly(request.Year, 1, 1);
        var end = new DateOnly(request.Year, 12, 31);

        // O yıl zaten kayıtlı tarihler: bunlar atlanır (İK'nın kendi eklediği ya da daha önce eklenmiş)
        var existing = await holidayRepository.GetWhereAsync(h => h.Date >= start && h.Date <= end);
        HashSet<DateOnly> existingDates = existing.Select(h => h.Date).ToHashSet();

        var added = new List<CompanyHoliday>();
        foreach (var fixedHoliday in TurkeyPublicHolidays.Fixed)
        {
            var date = new DateOnly(request.Year, fixedHoliday.Month, fixedHoliday.Day);
            if (existingDates.Contains(date))
            {
                continue;
            }

            var holiday = new CompanyHoliday
            {
                CompanyId = currentUser.CompanyId!.Value,
                Date = date,
                Name = fixedHoliday.Name,
                IsHalfDay = fixedHoliday.IsHalfDay
            };

            holidayRepository.Add(holiday);
            added.Add(holiday);
        }

        if (added.Count > 0)
        {
            // İşlem kaydı: tek kayıt, tatillerle aynı SaveChanges'te. 1 Aralık işinde işlemi yapan "Atria (otomatik)"
            // (arka plan işinde giriş yapmış kullanıcı yok, AuditLogWriter Sistem yazar). Hiçbiri eklenmediyse kayıt yok.
            await auditLog.AddAsync(BuildAuditEntry(request.Year, added), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }


        List<HolidayResult> results = added
            .Select(h => new HolidayResult(h.Id, h.Date, h.Name, h.IsHalfDay))
            .ToList();

        return BaseResult<AddedHolidaysResult>.Success(new AddedHolidaysResult(added.Count, TurkeyPublicHolidays.Fixed.Count - added.Count, results));
    }


    // "2027 için 9 tatil eklendi, 2 tanesi zaten vardı"; eklenen her tatil ayrıntıda bir satır
    private static AuditEntry BuildAuditEntry(int year, List<CompanyHoliday> added)
    {
        int skipped = TurkeyPublicHolidays.Fixed.Count - added.Count;
        string summary = $"{year} için {added.Count} tatil eklendi";
        if (skipped > 0)
        {
            summary += $", {skipped} tanesi zaten vardı";
        }

        return new AuditEntry
        {
            Event = AuditEvents.TurkeyHolidaysAdded,
            TargetType = AuditTargetType.Holiday,
            TargetName = $"{year} resmî tatilleri",
            Summary = summary,
            Details = added
                .Select(h => new AuditLogDetail { Label = HolidayAuditEntries.DescribeDate(h), Value = h.Name })
                .ToList()
        };
    }
}