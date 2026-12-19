using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Queries;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Companies.Handlers;

// "Sistemin oluşturacakları" kartı. Hiçbir şey kaydetmez ve kod ayırmaz.
public class PreviewCompanyQueryHandler(IRepository<Company> companyRepository)
    : IRequestHandler<PreviewCompanyQuery, BaseResult<CompanyPreviewResult>>
{
    public async Task<BaseResult<CompanyPreviewResult>> Handle(PreviewCompanyQuery request, CancellationToken cancellationToken)
    {
        string? codeSample = null;
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            codeSample = await CompanyCodeGenerator.FindAvailableAsync(request.Name.Trim(), companyRepository);
        }

        string? loginName = null;
        if (!string.IsNullOrWhiteSpace(request.ManagerFirstName) && !string.IsNullOrWhiteSpace(request.ManagerLastName))
        {
            loginName = LoginNameGenerator.CreateBase(request.ManagerFirstName.Trim(), request.ManagerLastName.Trim());
        }

        return BaseResult<CompanyPreviewResult>.Success(
            new CompanyPreviewResult(codeSample, loginName, TemporaryPasswordGenerator.Length));
    }
}