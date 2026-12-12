using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class GetLeaveDaysHandler(IRepository<CompanyHoliday> holidayRepository) : IRequestHandler<GetLeaveDaysQuery, BaseResult<LeaveDaysResult>>
{
    public async Task<BaseResult<LeaveDaysResult>> Handle(GetLeaveDaysQuery request, CancellationToken cancellationToken)
    {
        // Sadece aralıktaki tatiller okunur
        var holidays = await holidayRepository.GetWhereAsync(h => h.Date >= request.StartDate && h.Date <= request.EndDate);
        Dictionary<DateOnly, CompanyHoliday> holidaysByDate = holidays.ToDictionary(h => h.Date);

        decimal days = LeaveDayCalculator.Calculate(request.StartDate, request.EndDate, request.HalfDay, holidaysByDate);

        List<HolidayResult> holidayResults = holidays
            .OrderBy(h => h.Date)
            .Select(h => new HolidayResult(h.Id, h.Date, h.Name, h.IsHalfDay))
            .ToList();

        return BaseResult<LeaveDaysResult>.Success(new LeaveDaysResult(days, holidayResults));
    }
}