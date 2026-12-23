using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Ai.Services;

// Müdürün yapay zekâ kararını okuyan ve yazan TEK yer. Sadece müdür: İK de göremez.
public class CompanyAiConsentService(
    ICurrentUserService currentUser,
    UserManager<AppUser> userManager,
    CompanyAiAccess access,
    IRepository<AiConsent> consentRepository,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork)
{
    public async Task<BaseResult<CompanyAiResult>> GetResultAsync(CancellationToken cancellationToken)
    {
        (CompanyAiState? state, BaseResult<CompanyAiResult>? error) = await LoadAsync(cancellationToken);
        return error ?? BaseResult<CompanyAiResult>.Success(ToResult(state!));
    }

    // findError: bu karar şu anki durumda verilebilir mi? Verilemiyorsa ekrana yazılacak mesaj.
    public async Task<BaseResult<CompanyAiResult>> DecideAsync(
        AiConsentDecision decision, Func<CompanyAiState, string?> findError, CancellationToken cancellationToken)
    {
        (CompanyAiState? state, BaseResult<CompanyAiResult>? error) = await LoadAsync(cancellationToken);
        if (error is not null)
        {
            return error;
        }

        string? message = findError(state!);
        if (message is not null)
        {
            return BaseResult<CompanyAiResult>.Conflict(message);
        }

        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CompanyAiResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        consentRepository.Add(new AiConsent
        {
            CompanyId = state!.Company.Id,
            UserId = user.Id,
            UserName = user.FullName,
            Decision = decision,
            NoticeVersion = AiConsentNotice.CurrentVersion
        });

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.AiConsentChanged,
            TargetType = AuditTargetType.Company,
            TargetId = state.Company.Id,
            TargetName = state.Company.Name,
            Summary = Describe(decision),
            Details = [new AuditLogDetail { Label = "Yazının sürümü", Value = AiConsentNotice.CurrentVersion.ToString() }]
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetResultAsync(cancellationToken);
    }

    private async Task<(CompanyAiState? State, BaseResult<CompanyAiResult>? Error)> LoadAsync(CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return (null, BaseResult<CompanyAiResult>.Forbidden(CompanyAiTexts.ManagerOnly));
        }

        CompanyAiState? state = await access.GetAsync(companyId, cancellationToken);
        return state is null
            ? (null, BaseResult<CompanyAiResult>.NotFound("Şirket bulunamadı."))
            : (state, null);
    }

    private static CompanyAiResult ToResult(CompanyAiState state)
    {
        // Geçen aydan kalan istek bu ay sayılmaz
        DateTime? requestedAt = state.Setting?.ExtraRequestedAt >= AiMonth.StartUtc(AiMonth.Current()) ? state.Setting.ExtraRequestedAt : null;
        bool isRunning = state.Status is CompanyAiStatus.Active or CompanyAiStatus.LimitReached;

        return new CompanyAiResult(
            state.Status,
            ShouldAskConsent: state.Status == CompanyAiStatus.AwaitingManager,
            state.Consent?.Decision,
            state.Consent?.UserName,
            state.Consent?.CreatedAt,
            Math.Min(state.PercentUsed, 100),
            state.RenewsOn,
            HasExtra: state.ExtraUsd > 0,
            CanRequestExtra: isRunning && state.PercentUsed >= CompanyAiState.WarningPercent && requestedAt is null,
            requestedAt);
    }

    private static string Describe(AiConsentDecision decision)
    {
        switch (decision)
        {
            case AiConsentDecision.Accepted: return "Kabul edildi, yapay zekâ açıldı";
            case AiConsentDecision.Declined: return "“Şimdi değil” denildi";
            default: return "Kapatıldı";
        }
    }
}