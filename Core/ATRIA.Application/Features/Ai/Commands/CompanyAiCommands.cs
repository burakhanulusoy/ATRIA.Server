using ATRIA.Application.Base;
using ATRIA.Application.Features.Ai.Results;
using MediatR;

namespace ATRIA.Application.Features.Ai.Commands;

// ---------- UYGULAMA SAHİBİ ----------

public enum CompanyAiAction
{
    Enable = 1,    // "Aç": müdür kabul edene kadar yine çalışmaz
    Disable = 2,   // "Geri al"
    Pause = 3,     // "Durdur"
    Resume = 4     // "Devam ettir"
}

public record ChangeCompanyAiStateCommand(Guid CompanyId, CompanyAiAction Action) : IRequest<BaseResult<CompanyAiDetailResult>>;

// null: şirkete özel sınır kalkar, paketin sınırına döner
public record SetCompanyAiLimitCommand(Guid CompanyId, decimal? MonthlyLimitUsd) : IRequest<BaseResult<CompanyAiDetailResult>>;

// null: ortak sayıya döner. Hemen geçerli olur.
public record SetCompanyDailyQuestionsCommand(Guid CompanyId, int? DailyQuestionLimit) : IRequest<BaseResult<CompanyAiDetailResult>>;


// Sadece bu ay için
public record GrantAiExtraCommand(Guid CompanyId, decimal AmountUsd) : IRequest<BaseResult<CompanyAiDetailResult>>;

public record UpdateAiLimitsCommand(
    decimal TrialLimitUsd,
    decimal StarterLimitUsd,
    decimal StandardLimitUsd,
    decimal EnterpriseLimitUsd,
    decimal TotalLimitUsd,
    int DailyQuestionLimit) : IRequest<BaseResult<AiLimitsResult>>;

public record PauseAllAiCommand(string CurrentPassword) : IRequest<BaseResult<AiLimitsResult>>;

public record ResumeAllAiCommand : IRequest<BaseResult<AiLimitsResult>>;

// ---------- MÜDÜR ----------

// Accepted false: "Şimdi değil". NoticeVersion: ekranda okuduğu yazının sürümü.
public record DecideAiConsentCommand(bool Accepted, int NoticeVersion) : IRequest<BaseResult<CompanyAiResult>>;

public record TurnOffCompanyAiCommand : IRequest<BaseResult<CompanyAiResult>>;

// Hazır doldurulmuş destek talebi açar
public record RequestAiExtraCommand(string? Note) : IRequest<BaseResult<AiExtraRequestedResult>>;