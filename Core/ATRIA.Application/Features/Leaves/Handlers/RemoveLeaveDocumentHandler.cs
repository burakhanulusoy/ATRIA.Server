using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class RemoveLeaveDocumentHandler(
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    LeaveHistoryFactory historyFactory,
    IDocumentStorage documentStorage,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper,
    ILogger<RemoveLeaveDocumentHandler> logger) : IRequestHandler<RemoveLeaveDocumentCommand, BaseResult<LeaveRequestResult>>
{
    public async Task<BaseResult<LeaveRequestResult>> Handle(RemoveLeaveDocumentCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        LeaveRequest? leave = await leaveRepository.GetFirstAsync(l => l.Id == request.LeaveRequestId && l.UserId == userId);
        if (leave is null || leave.DocumentStorageKey is null)
        {
            return BaseResult<LeaveRequestResult>.NotFound("Belge bulunamadı.");
        }

        // Onaylanmış talebin belgesi kayıttır, kaldırılamaz (yerine yenisi yüklenebilir)
        if (!LeaveRules.IsPending(leave.Status))
        {
            return BaseResult<LeaveRequestResult>.Conflict("Belge sadece talep onay beklerken kaldırılabilir.");
        }

        string key = leave.DocumentStorageKey;

        // (DEĞİŞTİ) Geçmiş satırı LeaveHistoryFactory'den: işlemi yapanın adı ve rolü de yazılır
        LeaveRequestHistory history = await historyFactory.CreateAsync(leave, LeaveAction.DocumentRemoved, userId, leave.DocumentFileName);
        historyRepository.Add(history);

        leave.DocumentStorageKey = null;
        leave.DocumentFileName = null;
        leave.DocumentContentType = null;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await documentStorage.DeleteAsync(key, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "İzin belgesi S3'ten silinemedi: {Key}", key);
        }

        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }
}