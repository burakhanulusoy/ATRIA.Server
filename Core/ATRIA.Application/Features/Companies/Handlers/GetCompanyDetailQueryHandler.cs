using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Queries;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Handlers;

public class GetCompanyDetailQueryHandler(
    IRepository<Company> companyRepository,
    IUserReadService userReadService,
    ICompanyAdminStore companyAdminStore) : IRequestHandler<GetCompanyDetailQuery, BaseResult<CompanyDetailResult>>
{
    public async Task<BaseResult<CompanyDetailResult>> Handle(GetCompanyDetailQuery request, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(request.Id);
        if (company is null)
        {
            return BaseResult<CompanyDetailResult>.NotFound(CompanyMessages.NotFound);
        }

        int seatCount = await userReadService.CountSeatHoldersAsync(company.Id, cancellationToken);
        CompanyManagerRow? manager = await companyAdminStore.GetFirstManagerAsync(company.Id, cancellationToken);
        bool managerSecured = manager?.SecuredAt is not null;
        bool canResend = manager is not null && ManagerCredentialRules.CanSend(company.Status, manager.Status, managerSecured);
        bool identityCheckRequired = canResend && ManagerCredentialRules.RequiresIdentityCheck(company.Status, managerSecured);

        // Güvenlik bilgisi sadece pencerede gerekiyorsa okunur
        ManagerSecurityRow? security = identityCheckRequired
            ? await companyAdminStore.GetManagerSecurityAsync(company.Id, manager!.Id, cancellationToken)
            : null;

        CompanyState state = CompanyStateCalculator.Describe(company.Status, company.Plan, company.SubscriptionEndDate, AppTimeZone.TodayInTurkey());

        var result = new CompanyDetailResult
        {
            Id = company.Id,
            Code = company.Code,
            CreatedAt = company.CreatedAt,
            Name = company.Name,
            Sector = company.Sector,
            TaxOffice = company.TaxOffice,
            TaxNumber = company.TaxNumber,
            Phone = company.Phone,
            Email = company.Email,
            Address = company.Address,
            Plan = company.Plan,
            PlanText = DisplayNames.ForSubscriptionPlan(company.Plan),
            SubscriptionEndDate = company.SubscriptionEndDate,
            UserLimit = company.UserLimit,
            SeatCount = seatCount,
            Status = company.Status,
            DisplayStatus = state.Status,
            StatusText = CompanyStateCalculator.StatusText(state, managerSecured),
            DaysLeft = state.DaysLeft,
            SuspendsOn = state.SuspendsOn,
            Suspension = BuildSuspension(company),
            Manager = BuildManager(manager, security),
            CanResendManagerCredentials = canResend,
            ManagerIdentityCheckRequired = identityCheckRequired
        };

        return BaseResult<CompanyDetailResult>.Success(result);
    }

    private static CompanySuspensionResult? BuildSuspension(Company company)
    {
        if (company.Status != CompanyStatus.Suspended || company.SuspensionReason is null)
        {
            return null;
        }

        return new CompanySuspensionResult
        {
            Reason = company.SuspensionReason.Value,
            ReasonText = DisplayNames.ForSuspensionReason(company.SuspensionReason.Value),
            Note = company.SuspensionNote,
            SuspendedAt = company.SuspendedAt ?? company.UpdatedAt ?? company.CreatedAt
        };
    }

    private static CompanyManagerResult? BuildManager(CompanyManagerRow? manager, ManagerSecurityRow? security)
    {
        if (manager is null)
        {
            return null;
        }

        return new CompanyManagerResult
        {
            Id = manager.Id,
            FullName = manager.FullName,
            LoginName = manager.LoginName,
            Email = manager.Email,
            Status = manager.Status,
            StatusText = DisplayNames.ForAccountStatus(manager.Status),
            LastLoginAt = manager.LastLoginAt,
            MaskedPhone = ContactMask.Phone(manager.PhoneNumber),
            EmailChangedByOthersAt = security?.EmailChangedByOthersAt,
            Secured = BuildSecured(manager.SecuredAt, security?.Report)
        };
    }

    private static CompanyManagerSecuredResult? BuildSecured(DateTime? securedAt, AuditLog? report)
    {
        if (securedAt is not DateTime at)
        {
            return null;
        }

        return new CompanyManagerSecuredResult
        {
            At = at,
            ReportNumber = report is null ? null : AuditLogItemMapper.FormatNumber(report.Number, report.OccurredAt),
            SourceTitle = report?.Details.FirstOrDefault(d => d.Label == SecureAccountMessages.SourceDetailLabel)?.Value
        };
    }
}