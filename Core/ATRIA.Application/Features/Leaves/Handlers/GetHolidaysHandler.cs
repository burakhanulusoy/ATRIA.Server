using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class GetHolidaysHandler(IRepository<CompanyHoliday> holidayRepository) : IRequestHandler<GetHolidaysQuery, BaseResult<List<HolidayResult>>>
{
    public async Task<BaseResult<List<HolidayResult>>> Handle(GetHolidaysQuery request, CancellationToken cancellationToken)
    {
        var start = new DateOnly(request.Year, 1, 1);
        var end = new DateOnly(request.Year, 12, 31);

        // Şirket filtresi otomatik: sadece kendi şirketinin tatilleri gelir
        var holidays = await holidayRepository.GetWhereAsync(h => h.Date >= start && h.Date <= end);

        List<HolidayResult> results = holidays
            .OrderBy(h => h.Date)
            .Select(h => new HolidayResult(h.Id, h.Date, h.Name, h.IsHalfDay))
            .ToList();

        return BaseResult<List<HolidayResult>>.Success(results);
    }
}