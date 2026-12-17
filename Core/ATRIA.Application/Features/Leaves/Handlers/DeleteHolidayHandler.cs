using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class DeleteHolidayHandler(
    IRepository<CompanyHoliday> holidayRepository,
        IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteHolidayCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DeleteHolidayCommand request, CancellationToken cancellationToken)
    {
        CompanyHoliday? holiday = await holidayRepository.GetByIdAsync(request.Id);
        if (holiday is null)
        {
            return BaseResult<bool>.NotFound("Tatil bulunamadı.");
        }

        // Soft delete. Geçmiş taleplerin gün sayısı DEĞİŞMEZ (talep anında kaydedildi).
        holidayRepository.Delete(holiday);

        // İşlem kaydı: silmeyle aynı SaveChanges'te yazılır
        await auditLog.AddAsync(HolidayAuditEntries.Create(AuditEvents.HolidayDeleted, holiday), cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}