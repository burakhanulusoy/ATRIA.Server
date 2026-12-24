using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// Uygulama sahibinin bir şirketin yapay zekâsını değiştirdiği TEK yer: aç, geri al, durdur, devam ettir, sınır, günlük soru, ek hak.
public class CompanyAiAdmin(
    IRepository<CompanyAiSetting> settingRepository,
    IRepository<Company> companyRepository,
    CompanyAiAccess access,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork)
{
    // apply: ayarı değiştirir; yapılamıyorsa ekrana yazılacak hatayı döner.
    // companyEvent: şirketin işlem kaydına yazılacak olay (müdür okur: TUTAR YAZILMAZ). Boşsa şirketin kaydına yazılmaz.
    public async Task<BaseResult<CompanyAiDetailResult>> ChangeAsync(
        Guid companyId,
        Func<CompanyAiSetting, string?> apply,
        AuditEventDefinition? companyEvent,
        string? summary,
        CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(companyId);
        if (company is null)
        {
            return BaseResult<CompanyAiDetailResult>.NotFound(CompanyMessages.NotFound);
        }

        CompanyAiSetting? setting = await settingRepository.GetFirstAsync(s => s.CompanyId == companyId);
        bool isNew = setting is null;
        setting ??= new CompanyAiSetting { CompanyId = companyId };

        string? error = apply(setting);
        if (error is not null)
        {
            return BaseResult<CompanyAiDetailResult>.Conflict(error);
        }

        if (isNew)
        {
            settingRepository.Add(setting);
        }

        if (companyEvent is not null)
        {
            await auditLog.AddAsync(CreateEntry(company, companyEvent, summary), cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetDetailAsync(companyId, cancellationToken);
    }

    public async Task<BaseResult<CompanyAiDetailResult>> GetDetailAsync(Guid companyId, CancellationToken cancellationToken)
    {
        CompanyAiState? state = await access.GetAsync(companyId, cancellationToken);
        if (state is null)
        {
            return BaseResult<CompanyAiDetailResult>.NotFound(CompanyMessages.NotFound);
        }

        return BaseResult<CompanyAiDetailResult>.Success(new CompanyAiDetailResult(
            state.Company.Id,
            state.Company.Name,
            DisplayNames.ForSubscriptionPlan(state.Company.Plan),
            state.Status,
            CompanyAiTexts.ForStatus(state.Status, state.Consent?.Decision),
            state.SpentUsd,
            state.BaseLimitUsd,
            state.Setting?.CustomMonthlyLimitUsd is not null,
            state.ExtraUsd,
            state.LimitUsd,
            state.PercentUsed,
            state.RenewsOn,
            state.DailyQuestionLimit,
            state.Setting?.CustomDailyQuestionLimit is not null,
            state.CommonDailyQuestionLimit,
            state.Consent?.Decision,
            state.Consent?.UserName,
            state.Consent?.CreatedAt,
            state.Setting?.ExtraRequestedAt,
            state.Setting?.ExtraRequestTicketId));
    }

    // Şirketin işlem kaydı: yapan "Atria" görünür
    public static AuditEntry CreateEntry(Company company, AuditEventDefinition auditEvent, string? summary)
    {
        return new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = company.Name,
            TargetDetail = company.Code,
            Summary = summary,
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        };
    }
}