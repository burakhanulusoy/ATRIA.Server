using ATRIA.Application.Features.Companies.Commands;
using FluentValidation;

namespace ATRIA.Application.Features.Companies.Validators;

public class UpdateCompanyIdentityCommandValidator : AbstractValidator<UpdateCompanyIdentityCommand>
{
    public UpdateCompanyIdentityCommandValidator()
    {
        Include(new CompanyIdentityValidator());
    }
}