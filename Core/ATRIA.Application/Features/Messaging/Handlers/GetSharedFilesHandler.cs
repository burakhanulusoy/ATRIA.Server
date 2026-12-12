using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Messaging.Queries;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class GetSharedFilesHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IRepository<ConversationMember> memberRepository,
    IMessagingReadService messagingReadService,
    IChatAttachmentStorage attachmentStorage,
    ICurrentUserService currentUser) : IRequestHandler<GetSharedFilesQuery, BaseResult<SharedFilesPageResult>>
{
    // Bir mesajda en fazla 10 dosya olduğu için 30, sayfa sınırında bir mesajı bölmeden kesmeye yeter
    private const int PageSize = 30;

    public async Task<BaseResult<SharedFilesPageResult>> Handle(GetSharedFilesQuery request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<SharedFilesPageResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Conversation? conversation = await conversationRepository.GetByIdAsync(request.ConversationId, c => c.Members);
        if (conversation is null || !ConversationPermissions.CanRead(conversation, viewer))
        {
            return BaseResult<SharedFilesPageResult>.NotFound("Sohbet bulunamadı.");
        }

        ConversationMember? member = await memberRepository.GetFirstAsync(m => m.ConversationId == conversation.Id && m.UserId == viewer.UserId);
        long clearedBefore = member?.ClearedBeforeSequence ?? 0;

        // Bir FAZLA istenir: fazlası geldiyse devamı var
        List<SharedFileRow> rows = (await messagingReadService.GetSharedFilesAsync(conversation.Id, clearedBefore, request.BeforeSequence, PageSize + 1, cancellationToken)).ToList();

        bool hasMore = rows.Count > PageSize;
        long? nextBeforeSequence = null;

        if (hasMore)
        {
            // Sınırdaki mesajın dosyaları bu sayfadan tamamen çıkarılır, bir sonraki sayfada bütün olarak gelir
            long boundarySequence = rows[PageSize].Sequence;
            rows = rows.Where(r => r.Sequence > boundarySequence).ToList();
            nextBeforeSequence = boundarySequence + 1;   // "Sequence < boundary+1" = sınır mesajı dahil
        }

        var files = new List<SharedFileResult>();
        foreach (SharedFileRow row in rows)
        {
            files.Add(new SharedFileResult
            {
                Id = row.Id,
                MessageId = row.MessageId,
                Sequence = row.Sequence,
                FileName = row.FileName,
                ContentType = row.ContentType,
                SizeInBytes = row.SizeInBytes,
                IsImage = ChatFileTypes.IsImage(row.ContentType),
                Url = await attachmentStorage.GetDownloadUrlAsync(row.StorageKey, row.FileName, FileLimits.ChatLinkLifetime),
                CreatedAt = row.CreatedAt
            });
        }

        return BaseResult<SharedFilesPageResult>.Success(new SharedFilesPageResult
        {
            Files = files,
            HasMore = hasMore,
            NextBeforeSequence = nextBeforeSequence
        });
    }
}