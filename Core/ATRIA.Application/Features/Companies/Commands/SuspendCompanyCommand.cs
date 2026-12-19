using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Companies.Commands;

// POST /api/admin/companies/{id}/suspend: elle askıya alma. Neden: PaymentMissing, CompanyRequest ya da Other (not zorunlu).
// SubscriptionExpired sadece gece işinin nedenidir, buradan seçilemez.
public record SuspendCompanyCommand(Guid Id, CompanySuspensionReason Reason, string? Note) : IRequest<BaseResult<bool>>;