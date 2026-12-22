using ATRIA.Application.Features.SecurityMonitoring.Helpers;
using ATRIA.Application.Features.SecurityMonitoring.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.SecurityMonitoring.Validators;

public class GetSecurityOverviewQueryValidator : AbstractValidator<GetSecurityOverviewQuery>
{
    public GetSecurityOverviewQueryValidator()
    {
        RuleFor(x => x.Period)
            .Must(SecurityPeriod.IsValid)
            .WithMessage("Dönem 24h, 7d ya da 30d olmalı.");
    }
}