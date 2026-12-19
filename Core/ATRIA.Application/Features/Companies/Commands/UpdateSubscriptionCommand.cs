using ATRIA.Application.Base;
using ATRIA.Application.Features.Companies.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// PUT /api/admin/companies/{id}/subscription: paket, kişi sınırı ve bitiş tarihi (bitiş her pakette elle girilir).
// "Abonelik süresi doldu" nedeniyle askıdaki şirket ileri tarihli bitişle kendiliğinden açılır.
public record UpdateSubscriptionCommand(
    Guid Id,
    SubscriptionPlan Plan,
    int UserLimit,
    DateOnly SubscriptionEndDate) : IRequest<BaseResult<SubscriptionUpdatedResult>>;