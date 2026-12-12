using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class CreateHolidayHandler(
    IRepository<CompanyHoliday> holidayRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<CreateHolidayCommand, BaseResult<HolidayResult>>
{
    public async Task<BaseResult<HolidayResult>> Handle(CreateHolidayCommand request, CancellationToken cancellationToken)
    {
        // Aynı gün iki tatil olamaz (veritabanında da benzersiz indeks var; bu, anlaşılır mesaj için)
        if (await holidayRepository.AnyAsync(h => h.Date == request.Date))
        {
            return BaseResult<HolidayResult>.Conflict("Bu tarihte zaten bir tatil var.");
        }

        var holiday = new CompanyHoliday
        {
            CompanyId = currentUser.CompanyId!.Value,
            Date = request.Date,
            Name = request.Name.Trim(),
            IsHalfDay = request.IsHalfDay
        };

        holidayRepository.Add(holiday);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<HolidayResult>.Success(new HolidayResult(holiday.Id, holiday.Date, holiday.Name, holiday.IsHalfDay));
    }
}