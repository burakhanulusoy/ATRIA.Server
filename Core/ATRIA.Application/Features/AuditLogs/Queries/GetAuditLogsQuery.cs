using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Queries;

// GET /api/audit-logs?from=&to=&category=&severity=&actorUserId=&actorKind=&targetId=&ip=&search=&includeLogins=&page=
// Şirketin işlem kayıtları, yeniden eskiye, 20'li sayfa. Sadece müdür.
public record GetAuditLogsQuery(
    DateOnly? From,
    DateOnly? To,
    AuditCategory? Category,
    AuditSeverity? Severity,
    Guid? ActorUserId,
    AuditActorKind? ActorKind,
    Guid? TargetId,
    string? Ip,
    string? Search,
    bool? IncludeLogins,
    int? Page) : IRequest<BaseResult<PagedResult<AuditLogListItemResult>>>, IAuditLogFilter;