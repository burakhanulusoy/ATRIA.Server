using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class AddTurkeyHolidaysHandler(
    IRepository<CompanyHoliday> holidayRepository,
    IUnitOfWork unitOfWork,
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
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        List<HolidayResult> results = added
            .Select(h => new HolidayResult(h.Id, h.Date, h.Name, h.IsHalfDay))
            .ToList();

        return BaseResult<AddedHolidaysResult>.Success(new AddedHolidaysResult(added.Count, TurkeyPublicHolidays.Fixed.Count - added.Count, results));
    }
}