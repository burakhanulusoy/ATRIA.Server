using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Queries;

// GET /api/audit-logs/excel: listedeki süzgecin BÜTÜN sonuçları (sayfa yok), en fazla 50.000 kayıt. Sadece müdür.
public record ExportAuditLogsQuery(
    DateOnly? From,
    DateOnly? To,
    AuditCategory? Category,
    AuditSeverity? Severity,
    Guid? ActorUserId,
    AuditActorKind? ActorKind,
    Guid? TargetId,
    string? Ip,
    string? Search,
    bool? IncludeLogins) : IRequest<BaseResult<ExportFileResult>>, IAuditLogFilter;