using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Queries;
using ATRIA.Application.Features.Companies.Results;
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
            StatusText = state.Label,
            DaysLeft = state.DaysLeft,
            SuspendsOn = state.SuspendsOn,
            Suspension = BuildSuspension(company),
            Manager = BuildManager(manager),
            CanResendManagerCredentials = company.Status == CompanyStatus.Setup
                && manager is not null
                && manager.Status == AccountStatus.PendingFirstLogin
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

    private static CompanyManagerResult? BuildManager(CompanyManagerRow? manager)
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
            LastLoginAt = manager.LastLoginAt
        };
    }
}