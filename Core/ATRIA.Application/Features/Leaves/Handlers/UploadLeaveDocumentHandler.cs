using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class UploadLeaveDocumentHandler(
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    LeaveHistoryFactory historyFactory,
    IDocumentStorage documentStorage,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper,
    ILogger<UploadLeaveDocumentHandler> logger) : IRequestHandler<UploadLeaveDocumentCommand, BaseResult<LeaveRequestResult>>
{
    public async Task<BaseResult<LeaveRequestResult>> Handle(UploadLeaveDocumentCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        // Sadece talep sahibi belge ekler. Başkasının talebi "bulunamadı" görünür (varlığı da sızmasın).
        LeaveRequest? leave = await leaveRepository.GetFirstAsync(l => l.Id == request.LeaveRequestId && l.UserId == userId);
        if (leave is null)
        {
            return BaseResult<LeaveRequestResult>.NotFound("İzin talebi bulunamadı.");
        }

        if (leave.Status == LeaveStatus.Rejected || leave.Status == LeaveStatus.Cancelled)
        {
            return BaseResult<LeaveRequestResult>.Conflict("Reddedilen ya da iptal edilen talebe belge eklenemez.");
        }

        // Dosyanın içeriği beyan edilen türde mi? (uzantısı .pdf olan bir .exe reddedilir)
        if (!await FileSignatures.MatchesContentTypeAsync(request.Content, request.ContentType, cancellationToken))
        {
            return BaseResult<LeaveRequestResult>.Fail("File", "Dosyanın içeriği türüyle uyuşmuyor.", ErrorType.Validation);
        }

        // Önce S3'e yükle, sonra veritabanına yaz
        string newKey = await documentStorage.UploadToFolderAsync($"leaves/{leave.CompanyId}/{leave.Id}", request.Content, request.ContentType, cancellationToken);
        string? oldKey = leave.DocumentStorageKey;

        leave.DocumentStorageKey = newKey;
        leave.DocumentFileName = Path.GetFileName(request.FileName);
        leave.DocumentContentType = request.ContentType;

        // (DEĞİŞTİ) Geçmiş satırı LeaveHistoryFactory'den: işlemi yapanın adı ve rolü de yazılır
        LeaveRequestHistory history = await historyFactory.CreateAsync(leave, LeaveAction.DocumentAdded, userId, leave.DocumentFileName);
        historyRepository.Add(history);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Kayıt başarısızsa yüklenen dosya S3'te sahipsiz kalmasın
            await documentStorage.DeleteAsync(newKey, cancellationToken);
            throw;
        }

        // Kayıt başarılı: eski belge silinir. Silinemezse işlemi bozmuyoruz, loga yazıyoruz.
        if (oldKey is not null)
        {
            try
            {
                await documentStorage.DeleteAsync(oldKey, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Eski izin belgesi S3'ten silinemedi: {Key}", oldKey);
            }
        }

        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }
}