using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Companies.Commands;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Application.Features.Companies.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Handlers;

// Paket, kişi sınırı ve bitiş. Kişi sınırı şirketteki kişi sayısının altına inemez.
// "Abonelik süresi doldu" nedeniyle askıdaki şirket, ileri tarihli bitişle aynı kayıtta askıdan çıkar.
public class UpdateSubscriptionCommandHandler(
    IRepository<Company> companyRepository,
    IUserReadService userReadService,
    CompanySuspensionService suspensionService,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateSubscriptionCommand, BaseResult<SubscriptionUpdatedResult>>
{
    public async Task<BaseResult<SubscriptionUpdatedResult>> Handle(UpdateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(request.Id);
        if (company is null)
        {
            return BaseResult<SubscriptionUpdatedResult>.NotFound(CompanyMessages.NotFound);
        }

        int seatCount = await userReadService.CountSeatHoldersAsync(company.Id, cancellationToken);
        if (request.UserLimit < seatCount)
        {
            return BaseResult<SubscriptionUpdatedResult>.Fail(
                nameof(request.UserLimit), CompanyMessages.UserLimitBelowSeats(seatCount), ErrorType.Conflict);
        }

        var changes = new AuditChangeList();
        changes.Track("Paket", DisplayNames.ForSubscriptionPlan(company.Plan), DisplayNames.ForSubscriptionPlan(request.Plan));
        changes.Track("Kişi sınırı", AuditValueFormat.People(company.UserLimit), AuditValueFormat.People(request.UserLimit));
        changes.Track("Abonelik bitişi", AuditValueFormat.Date(company.SubscriptionEndDate), AuditValueFormat.Date(request.SubscriptionEndDate));

        if (!changes.HasChanges)
        {
            return BaseResult<SubscriptionUpdatedResult>.Success(new SubscriptionUpdatedResult(false, company.Status));
        }

        company.Plan = request.Plan;
        company.UserLimit = request.UserLimit;
        company.SubscriptionEndDate = request.SubscriptionEndDate;
        // Uyarı e-postalarının kaydı bitiş tarihine bağlı: yeni tarih için 7 ve 1 gün kala uyarılar baştan gider

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.CompanySubscriptionChanged,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = company.Name,
            TargetDetail = company.Code,
            Summary = changes.BuildSummary(),
            Changes = changes.Items,
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        }, cancellationToken);

        // Elle askıya alınan şirket abonelik değişince açılmaz; sadece süresi dolduğu için askıya alınan açılır
        bool reactivate = company.Status == CompanyStatus.Suspended
            && company.SuspensionReason == CompanySuspensionReason.SubscriptionExpired
            && !SubscriptionRules.IsPastGrace(company.SubscriptionEndDate, AppTimeZone.TodayInTurkey());

        if (reactivate)
        {
            await suspensionService.PrepareReactivationAsync(company, "Abonelik yenilendi", cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return BaseResult<SubscriptionUpdatedResult>.Success(new SubscriptionUpdatedResult(reactivate, company.Status));
    }
}