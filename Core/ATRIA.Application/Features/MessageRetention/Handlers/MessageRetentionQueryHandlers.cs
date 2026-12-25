using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.MessageRetention.Helpers;
using ATRIA.Application.Features.MessageRetention.Queries;
using ATRIA.Application.Features.MessageRetention.Results;
using ATRIA.Application.Features.MessageRetention.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.MessageRetention.Handlers;

// Şirket bilgileri sayfasındaki satır. Müdür ve İK görür (endpoint kuralı), sadece müdür değiştirir.
public class GetMessageRetentionHandler(MessageRetentionService retention, ICurrentUserService currentUser)
    : IRequestHandler<GetMessageRetentionQuery, BaseResult<MessageRetentionResult>>
{
    public async Task<BaseResult<MessageRetentionResult>> Handle(GetMessageRetentionQuery request, CancellationToken cancellationToken)
    {
        MessageRetentionPolicy policy = await retention.LoadAsync(currentUser.CompanyId!.Value);

        return BaseResult<MessageRetentionResult>.Success(await retention.BuildResultAsync(policy, cancellationToken));
    }
}

// Pencerede yıl seçilince: ne zaman başlar, kaç mesaj silinir?
public class PreviewMessageRetentionHandler(MessageRetentionService retention, ICurrentUserService currentUser)
    : IRequestHandler<PreviewMessageRetentionQuery, BaseResult<MessageRetentionPreviewResult>>
{
    public async Task<BaseResult<MessageRetentionPreviewResult>> Handle(PreviewMessageRetentionQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<MessageRetentionPreviewResult>.Forbidden(MessageRetentionTexts.ManagerOnly);
        }

        MessageRetentionPolicy policy = await retention.LoadAsync(companyId);
        if (policy.PausedAt is not null)
        {
            return BaseResult<MessageRetentionPreviewResult>.Conflict(MessageRetentionTexts.PausedNoChange);
        }

        if (request.Years >= policy.Years)
        {
            MessageRetentionChange change = request.Years == policy.Years ? MessageRetentionChange.None : MessageRetentionChange.Extend;
            return BaseResult<MessageRetentionPreviewResult>.Success(new MessageRetentionPreviewResult(request.Years, change, null, 0, 0));
        }

        DateOnly startsOn = MessageRetentionService.WaitEnd();
        MessageRetentionCounts counts = await retention.CountAsync(companyId, startsOn, request.Years, cancellationToken);

        return BaseResult<MessageRetentionPreviewResult>.Success(
            new MessageRetentionPreviewResult(request.Years, MessageRetentionChange.Shorten, startsOn, counts.Messages, counts.Files));
    }
}