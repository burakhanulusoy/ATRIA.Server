using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Results;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Queries;

// GET /api/audit-logs/{id}: tek kaydın ayrıntısı (ayrıntı paneli). Sadece müdür.
public record GetAuditLogQuery(Guid Id) : IRequest<BaseResult<AuditLogDetailResult>>;