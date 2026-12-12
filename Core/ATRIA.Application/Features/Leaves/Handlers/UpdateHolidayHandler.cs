using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class UpdateHolidayHandler(
    IRepository<CompanyHoliday> holidayRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateHolidayCommand, BaseResult<HolidayResult>>
{
    public async Task<BaseResult<HolidayResult>> Handle(UpdateHolidayCommand request, CancellationToken cancellationToken)
    {
        CompanyHoliday? holiday = await holidayRepository.GetByIdAsync(request.Id);
        if (holiday is null)
        {
            return BaseResult<HolidayResult>.NotFound("Tatil bulunamadı.");
        }

        // Tarih değişiyorsa yeni tarihte başka bir tatil olmamalı
        if (holiday.Date != request.Date && await holidayRepository.AnyAsync(h => h.Date == request.Date))
        {
            return BaseResult<HolidayResult>.Conflict("Bu tarihte zaten bir tatil var.");
        }

        holiday.Date = request.Date;
        holiday.Name = request.Name.Trim();
        holiday.IsHalfDay = request.IsHalfDay;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<HolidayResult>.Success(new HolidayResult(holiday.Id, holiday.Date, holiday.Name, holiday.IsHalfDay));
    }
}