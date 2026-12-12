using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class CreateUploadUrlHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IChatAttachmentStorage attachmentStorage,
    ICurrentUserService currentUser) : IRequestHandler<CreateUploadUrlCommand, BaseResult<UploadUrlResult>>
{
    public async Task<BaseResult<UploadUrlResult>> Handle(CreateUploadUrlCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<UploadUrlResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Yazamayan biri dosya da yükleyemez
        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<UploadUrlResult>.NotFound("Sohbet bulunamadı.");
        }

        if (!ConversationPermissions.CanWrite(conversation, viewer))
        {
            return BaseResult<UploadUrlResult>.Forbidden("Bu sohbete yazma yetkiniz yok.");
        }

        // Geçici yol: kimin, hangi sohbete yüklediği yolun içinde
        Guid uploadId = Guid.CreateVersion7();
        string key = ChatStorageKeys.Pending(viewer.CompanyId, conversation.Id, viewer.UserId, uploadId, request.ContentType);

        string uploadUrl = await attachmentStorage.CreateUploadUrlAsync(key, request.ContentType, FileLimits.ChatUploadUrlLifetime);
        DateTime expiresAt = DateTime.UtcNow.Add(FileLimits.ChatUploadUrlLifetime);

        return BaseResult<UploadUrlResult>.Success(new UploadUrlResult(uploadId, uploadUrl, expiresAt));
    }
}