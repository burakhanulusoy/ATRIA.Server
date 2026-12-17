using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class UpdateHolidayHandler(
    IRepository<CompanyHoliday> holidayRepository,
        IAuditLog auditLog,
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

        // İşlem kaydı için önce / sonra (değişmeyen alan listeye girmez)
        var changes = new AuditChangeList();
        changes.Track("Ad", holiday.Name, request.Name.Trim());
        changes.Track("Tarih", AuditValueFormat.Date(holiday.Date), AuditValueFormat.Date(request.Date));
        changes.Track("Yarım gün", AuditValueFormat.YesNo(holiday.IsHalfDay), AuditValueFormat.YesNo(request.IsHalfDay));

        holiday.Date = request.Date;
        holiday.Name = request.Name.Trim();
        holiday.IsHalfDay = request.IsHalfDay;

        // Bir şey değiştiyse kayda yaz (tatille aynı SaveChanges'te)
        if (changes.HasChanges)
        {
            await auditLog.AddAsync(HolidayAuditEntries.Create(AuditEvents.HolidayUpdated, holiday, changes), cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<HolidayResult>.Success(new HolidayResult(holiday.Id, holiday.Date, holiday.Name, holiday.IsHalfDay));
    }
}