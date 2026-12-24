using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Ai.Handlers;

// Paketlerin sınırları, toplam sınır ve günlük soru sayısı. Hemen geçerli olur.
public class UpdateAiLimitsHandler(AiLimitEditor editor, IAuditLog auditLog, IMeetingNotesScheduler notesScheduler, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateAiLimitsCommand, BaseResult<AiLimitsResult>>
{
    public async Task<BaseResult<AiLimitsResult>> Handle(UpdateAiLimitsCommand request, CancellationToken cancellationToken)
    {
        AiLimitSettings limits = await editor.GetForEditAsync();

        var changes = new AuditChangeList();
        changes.Track("Deneme", AiMoney.Format(limits.TrialLimitUsd), AiMoney.Format(request.TrialLimitUsd));
        changes.Track("Başlangıç", AiMoney.Format(limits.StarterLimitUsd), AiMoney.Format(request.StarterLimitUsd));
        changes.Track("Standart", AiMoney.Format(limits.StandardLimitUsd), AiMoney.Format(request.StandardLimitUsd));
        changes.Track("Kurumsal", AiMoney.Format(limits.EnterpriseLimitUsd), AiMoney.Format(request.EnterpriseLimitUsd));
        changes.Track("Toplam", AiMoney.Format(limits.TotalLimitUsd), AiMoney.Format(request.TotalLimitUsd));
        changes.Track("Günlük soru", limits.DailyQuestionLimit.ToString(), request.DailyQuestionLimit.ToString());

        if (changes.HasChanges)
        {
            limits.TrialLimitUsd = request.TrialLimitUsd;
            limits.StarterLimitUsd = request.StarterLimitUsd;
            limits.StandardLimitUsd = request.StandardLimitUsd;
            limits.EnterpriseLimitUsd = request.EnterpriseLimitUsd;
            limits.TotalLimitUsd = request.TotalLimitUsd;
            limits.DailyQuestionLimit = request.DailyQuestionLimit;

            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.AiLimitsChanged,
                TargetType = AuditTargetType.AiSettings,
                TargetName = "Aylık sınırlar",
                Summary = changes.BuildSummary(),
                Changes = changes.Items
            }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return BaseResult<AiLimitsResult>.Success(AiResultMapper.ToResult(limits));
    }
}

// "Hepsini durdur": şifre ister. Şirketlerin kendi ayarına dokunmaz, devam ettirince her biri önceki hâline döner.
public class PauseAllAiHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    CurrentPasswordChecker passwordChecker,
    AiLimitEditor editor,
    IMeetingNotesScheduler notesScheduler,
    IUnitOfWork unitOfWork) : IRequestHandler<PauseAllAiCommand, BaseResult<AiLimitsResult>>
{
    public async Task<BaseResult<AiLimitsResult>> Handle(PauseAllAiCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<AiLimitsResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        // Ortak kontrol Profilim'in "sen" dilindeki mesajını döner; panelde "siz" karşılığı yazılır
        string? passwordError = await passwordChecker.CheckAsync(user, request.CurrentPassword, cancellationToken);
        if (passwordError is not null)
        {
            string message = passwordError == ProfileMessages.Locked ? BackupCodeMessages.Locked : BackupCodeMessages.WrongPassword;
            return BaseResult<AiLimitsResult>.Fail(nameof(request.CurrentPassword), message);
        }

        AiLimitSettings limits = await editor.GetForEditAsync();
        if (limits.AllPausedAt is not null)
        {
            return BaseResult<AiLimitsResult>.Conflict(CompanyAiTexts.AllAlreadyPaused);
        }

        limits.AllPausedAt = DateTime.UtcNow;
        await editor.WriteAllCompaniesAuditAsync("Durduruldu", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);


        notesScheduler.StopWhereAiIsClosed();

        return BaseResult<AiLimitsResult>.Success(AiResultMapper.ToResult(limits));
    }
}

public class ResumeAllAiHandler(AiLimitEditor editor, IUnitOfWork unitOfWork) : IRequestHandler<ResumeAllAiCommand, BaseResult<AiLimitsResult>>
{
    public async Task<BaseResult<AiLimitsResult>> Handle(ResumeAllAiCommand request, CancellationToken cancellationToken)
    {
        AiLimitSettings limits = await editor.GetForEditAsync();
        if (limits.AllPausedAt is null)
        {
            return BaseResult<AiLimitsResult>.Conflict(CompanyAiTexts.AllNotPaused);
        }

        limits.AllPausedAt = null;
        await editor.WriteAllCompaniesAuditAsync("Devam ettirildi", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<AiLimitsResult>.Success(AiResultMapper.ToResult(limits));
    }
}