using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Queries;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Support.Commands;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Ai.Handlers;

// Şirket yönetimindeki "Yapay zekâ" satırı. Müdür tutar görmez, sadece yüzde.
public class GetCompanyAiHandler(CompanyAiConsentService consentService) : IRequestHandler<GetCompanyAiQuery, BaseResult<CompanyAiResult>>
{
    public async Task<BaseResult<CompanyAiResult>> Handle(GetCompanyAiQuery request, CancellationToken cancellationToken)
    {
        return await consentService.GetResultAsync(cancellationToken);
    }
}

public class GetAiConsentTextHandler(ICurrentUserService currentUser, CompanyAiAccess access)
    : IRequestHandler<GetAiConsentTextQuery, BaseResult<AiConsentTextResult>>
{
    public async Task<BaseResult<AiConsentTextResult>> Handle(GetAiConsentTextQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<AiConsentTextResult>.Forbidden(CompanyAiTexts.ManagerOnly);
        }

        AiConsent? consent = (await access.GetAsync(companyId, cancellationToken))?.Consent;
        int? acceptedVersion = consent?.Decision == AiConsentDecision.Accepted ? consent.NoticeVersion : null;

        return BaseResult<AiConsentTextResult>.Success(AiConsentText.For(acceptedVersion));
    }
}

// "Kabul ediyorum" ya da "Şimdi değil"
public class DecideAiConsentHandler(CompanyAiConsentService consentService) : IRequestHandler<DecideAiConsentCommand, BaseResult<CompanyAiResult>>
{
    public async Task<BaseResult<CompanyAiResult>> Handle(DecideAiConsentCommand request, CancellationToken cancellationToken)
    {
        AiConsentDecision decision = request.Accepted ? AiConsentDecision.Accepted : AiConsentDecision.Declined;

        return await consentService.DecideAsync(decision, state =>
        {
            if (state.Status == CompanyAiStatus.NotEnabled)
            {
                return CompanyAiTexts.NotOpenedByAtria;
            }

            // Eski sekmede eski yazıyı okuyup yenisini kabul etmiş sayılmasın
            if (request.NoticeVersion != AiConsentNotice.CurrentVersion)
            {
                return CompanyAiTexts.NoticeChanged;
            }

            bool isWaiting = state.Status == CompanyAiStatus.AwaitingManager;
            if (request.Accepted)
            {
                return isWaiting || state.Status == CompanyAiStatus.ClosedByManager ? null : CompanyAiTexts.UseTurnOff;
            }

            if (isWaiting)
            {
                return null;
            }

            return state.Status == CompanyAiStatus.ClosedByManager ? CompanyAiTexts.AlreadyClosed : CompanyAiTexts.UseTurnOff;
        }, cancellationToken);
    }
}

// "Kapat": ses gönderimi hemen durur, eski özetler silinmez
public class TurnOffCompanyAiHandler(CompanyAiConsentService consentService, IMeetingNotesScheduler notesScheduler)
    : IRequestHandler<TurnOffCompanyAiCommand, BaseResult<CompanyAiResult>>
{
    public async Task<BaseResult<CompanyAiResult>> Handle(TurnOffCompanyAiCommand request, CancellationToken cancellationToken)
    {
        BaseResult<CompanyAiResult> result = await consentService.DecideAsync(AiConsentDecision.TurnedOff,
            state => state.Status is CompanyAiStatus.NotEnabled or CompanyAiStatus.AwaitingManager or CompanyAiStatus.ClosedByManager
                ? CompanyAiTexts.AlreadyClosed
                : null,
            cancellationToken);

        if (result.IsSuccessful)
        {
            notesScheduler.StopWhereAiIsClosed();
        }

        return result;
    }
}

// "Ek kullanım iste": hazır doldurulmuş destek talebi açar, uygulama sahibinin ekranında şirketin yanında görünür
public class RequestAiExtraHandler(
    ICurrentUserService currentUser,
    CompanyAiAccess access,
    IRepository<CompanyAiSetting> settingRepository,
    IUnitOfWork unitOfWork,
    IMediator mediator) : IRequestHandler<RequestAiExtraCommand, BaseResult<AiExtraRequestedResult>>
{
    public async Task<BaseResult<AiExtraRequestedResult>> Handle(RequestAiExtraCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.CompanyId is not Guid companyId || !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<AiExtraRequestedResult>.Forbidden(CompanyAiTexts.ManagerOnly);
        }

        CompanyAiState? state = await access.GetAsync(companyId, cancellationToken);
        bool canRequest = state?.Status is CompanyAiStatus.Active or CompanyAiStatus.LimitReached && state.PercentUsed >= CompanyAiState.WarningPercent;
        if (!canRequest)
        {
            return BaseResult<AiExtraRequestedResult>.Conflict(CompanyAiTexts.ExtraTooEarly);
        }

        if (state!.Setting!.ExtraRequestedAt >= AiMonth.StartUtc(AiMonth.Current()))
        {
            return BaseResult<AiExtraRequestedResult>.Conflict(CompanyAiTexts.ExtraAlreadyRequested);
        }

        string description = $"Ay sonuna kadar ek yapay zekâ kullanımı istiyoruz. Bu ay kullanılan hak: %{Math.Min(state.PercentUsed, 100)}.";
        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            description = $"{description}\n\n{request.Note.Trim()}";
        }

        BaseResult<SupportTicketCreatedResult> ticket = await mediator.Send(new CreateSupportTicketCommand(
            SupportTopic.Subscription, SupportPriority.Normal, "Ek yapay zekâ kullanımı", description, IncludeDevice: false, Attachments: null), cancellationToken);
        if (!ticket.IsSuccessful)
        {
            return BaseResult<AiExtraRequestedResult>.Conflict(ticket.Errors.First().ErrorMessage);
        }

        CompanyAiSetting setting = (await settingRepository.GetFirstAsync(s => s.CompanyId == companyId))!;
        setting.ExtraRequestedAt = DateTime.UtcNow;
        setting.ExtraRequestTicketId = ticket.Data!.Id;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<AiExtraRequestedResult>.Success(new AiExtraRequestedResult(ticket.Data.Id, ticket.Data.Number));
    }
}