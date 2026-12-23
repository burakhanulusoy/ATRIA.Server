using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Queries;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Handlers;

public class GetCompanyAiDetailHandler(CompanyAiAdmin admin) : IRequestHandler<GetCompanyAiDetailQuery, BaseResult<CompanyAiDetailResult>>
{
    public async Task<BaseResult<CompanyAiDetailResult>> Handle(GetCompanyAiDetailQuery request, CancellationToken cancellationToken)
    {
        return await admin.GetDetailAsync(request.CompanyId, cancellationToken);
    }
}

// Aç, geri al, durdur, devam ettir
public class ChangeCompanyAiStateHandler(CompanyAiAdmin admin) : IRequestHandler<ChangeCompanyAiStateCommand, BaseResult<CompanyAiDetailResult>>
{
    public async Task<BaseResult<CompanyAiDetailResult>> Handle(ChangeCompanyAiStateCommand request, CancellationToken cancellationToken)
    {
        return await admin.ChangeAsync(
            request.CompanyId, setting => Apply(setting, request.Action), AuditEvents.AiStateChanged, Describe(request.Action), cancellationToken);
    }

    private static string? Apply(CompanyAiSetting setting, CompanyAiAction action)
    {
        DateTime now = DateTime.UtcNow;

        switch (action)
        {
            case CompanyAiAction.Enable:
                if (setting.EnabledAt is not null)
                {
                    return CompanyAiTexts.AlreadyEnabled;
                }

                setting.EnabledAt = now;
                setting.PausedAt = null;
                return null;

            case CompanyAiAction.Disable:
                if (setting.EnabledAt is null)
                {
                    return CompanyAiTexts.NotEnabled;
                }

                setting.EnabledAt = null;
                setting.PausedAt = null;
                return null;

            case CompanyAiAction.Pause:
                if (setting.EnabledAt is null)
                {
                    return CompanyAiTexts.NotEnabled;
                }

                if (setting.PausedAt is not null)
                {
                    return CompanyAiTexts.AlreadyPaused;
                }

                setting.PausedAt = now;
                return null;

            default:
                if (setting.PausedAt is null)
                {
                    return CompanyAiTexts.NotPaused;
                }

                setting.PausedAt = null;
                return null;
        }
    }

    private static string Describe(CompanyAiAction action)
    {
        switch (action)
        {
            case CompanyAiAction.Enable: return "Açıldı";
            case CompanyAiAction.Disable: return "Kapatıldı";
            case CompanyAiAction.Pause: return "Durduruldu";
            default: return "Devam ettirildi";
        }
    }
}

// Tutar müdürün okuduğu kayda yazılmaz
public class SetCompanyAiLimitHandler(CompanyAiAdmin admin) : IRequestHandler<SetCompanyAiLimitCommand, BaseResult<CompanyAiDetailResult>>
{
    public async Task<BaseResult<CompanyAiDetailResult>> Handle(SetCompanyAiLimitCommand request, CancellationToken cancellationToken)
    {
        return await admin.ChangeAsync(request.CompanyId, setting =>
        {
            setting.CustomMonthlyLimitUsd = request.MonthlyLimitUsd;
            return null;
        }, companyEvent: null, summary: null, cancellationToken);
    }
}

public class GrantAiExtraHandler(CompanyAiAdmin admin, IRepository<AiExtraAllowance> extraRepository)
    : IRequestHandler<GrantAiExtraCommand, BaseResult<CompanyAiDetailResult>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<CompanyAiDetailResult>> Handle(GrantAiExtraCommand request, CancellationToken cancellationToken)
    {
        DateOnly month = AiMonth.Current();
        string lastDay = month.AddMonths(1).AddDays(-1).ToString("d MMMM yyyy", Turkish);

        return await admin.ChangeAsync(request.CompanyId, setting =>
        {
            if (setting.EnabledAt is null)
            {
                return CompanyAiTexts.NotEnabled;
            }

            setting.ExtraRequestedAt = null;
            setting.ExtraRequestTicketId = null;
            extraRepository.Add(new AiExtraAllowance { CompanyId = request.CompanyId, Month = month, AmountUsd = request.AmountUsd });
            return null;
        }, AuditEvents.AiExtraGranted, $"{lastDay} gününe kadar geçerli", cancellationToken);
    }
}