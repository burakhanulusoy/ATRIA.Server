using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.MessageRetention.Commands;
using ATRIA.Application.Features.MessageRetention.Helpers;
using ATRIA.Application.Features.MessageRetention.Results;
using ATRIA.Application.Features.MessageRetention.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.MessageRetention.Handlers;

// Uzatma hemen geçerli olur. Kısaltma 30 gün bekler, o güne kadar eski süreyle devam edilir.
public class ChangeMessageRetentionHandler(MessageRetentionService retention, ICurrentUserService currentUser)
    : IRequestHandler<ChangeMessageRetentionCommand, BaseResult<MessageRetentionResult>>
{
    public async Task<BaseResult<MessageRetentionResult>> Handle(ChangeMessageRetentionCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<MessageRetentionResult>.Forbidden(MessageRetentionTexts.ManagerOnly);
        }

        MessageRetentionPolicy policy = await retention.LoadAsync(companyId);
        if (policy.PausedAt is not null)
        {
            return BaseResult<MessageRetentionResult>.Conflict(MessageRetentionTexts.PausedNoChange);
        }

        // Zaten bu süre geçerliyse ya da aynı kısaltma bekliyorsa bir şey yapılmaz (bekleme baştan başlamaz)
        if (request.Years != (policy.PendingYears ?? policy.Years))
        {
            await ApplyAsync(policy, request.Years, cancellationToken);
        }

        return BaseResult<MessageRetentionResult>.Success(await retention.BuildResultAsync(policy, cancellationToken));
    }

    private async Task ApplyAsync(MessageRetentionPolicy policy, int years, CancellationToken cancellationToken)
    {
        var changes = new AuditChangeList();
        AuditEventDefinition auditEvent = AuditEvents.MessageRetentionChanged;

        if (years == policy.Years)
        {
            // "7 yılda kalsın": bekleyen kısaltmadan vazgeçildi
            changes.Track("Saklama süresi", $"{AuditValueFormat.Years(policy.PendingYears!.Value)} (bekliyordu)", AuditValueFormat.Years(years));
            auditEvent = AuditEvents.MessageRetentionChangeCancelled;
            policy.ClearPending();
        }
        else
        {
            changes.Track("Saklama süresi", AuditValueFormat.Years(policy.Years), AuditValueFormat.Years(years));

            if (years > policy.Years)
            {
                policy.Years = years;
                policy.ClearPending();
            }
            else
            {
                policy.PendingYears = years;
                policy.PendingFrom = MessageRetentionService.WaitEnd();
            }
        }

        await retention.SaveAsync(policy, auditEvent, changes, policy.PendingFrom, cancellationToken);
    }
}

// "Silmeyi durdur": süresi dolan mesajlar da kalır, bekleyen kısaltma da durur
public class PauseMessageDeletionHandler(MessageRetentionService retention, ICurrentUserService currentUser)
    : IRequestHandler<PauseMessageDeletionCommand, BaseResult<MessageRetentionResult>>
{
    public async Task<BaseResult<MessageRetentionResult>> Handle(PauseMessageDeletionCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<MessageRetentionResult>.Forbidden(MessageRetentionTexts.ManagerOnly);
        }

        MessageRetentionPolicy policy = await retention.LoadAsync(companyId);
        if (policy.PausedAt is not null)
        {
            return BaseResult<MessageRetentionResult>.Conflict(MessageRetentionTexts.AlreadyPaused);
        }

        policy.PausedAt = DateTime.UtcNow;
        policy.ResumesOn = null;
        await retention.SaveAsync(policy, AuditEvents.MessageDeletionPaused, new AuditChangeList(), null, cancellationToken);

        return BaseResult<MessageRetentionResult>.Success(await retention.BuildResultAsync(policy, cancellationToken));
    }
}

// "Silmeyi yeniden aç": birikmiş mesajlar o gece gitmesin diye 30 gün beklenir. Bekleyen kısaltma da aynı gün başlar.
public class ResumeMessageDeletionHandler(MessageRetentionService retention, ICurrentUserService currentUser)
    : IRequestHandler<ResumeMessageDeletionCommand, BaseResult<MessageRetentionResult>>
{
    public async Task<BaseResult<MessageRetentionResult>> Handle(ResumeMessageDeletionCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<MessageRetentionResult>.Forbidden(MessageRetentionTexts.ManagerOnly);
        }

        MessageRetentionPolicy policy = await retention.LoadAsync(companyId);
        if (policy.PausedAt is null)
        {
            return BaseResult<MessageRetentionResult>.Conflict(MessageRetentionTexts.NotPaused);
        }

        policy.PausedAt = null;
        policy.ResumesOn = MessageRetentionService.WaitEnd();
        policy.PendingFrom = policy.PendingYears is null ? null : policy.ResumesOn;
        await retention.SaveAsync(policy, AuditEvents.MessageDeletionResumed, new AuditChangeList(), policy.ResumesOn, cancellationToken);

        return BaseResult<MessageRetentionResult>.Success(await retention.BuildResultAsync(policy, cancellationToken));
    }
}