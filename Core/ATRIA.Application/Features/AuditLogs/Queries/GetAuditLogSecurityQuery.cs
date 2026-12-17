using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Results;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Queries;

// GET /api/audit-logs/security?from=&to=: güvenlik bölümü (sayılar, saat dağılımı, en çok deneme gelen IP'ler). Sadece müdür.
public record GetAuditLogSecurityQuery(DateOnly? From, DateOnly? To) : IRequest<BaseResult<AuditLogSecurityResult>>, IAuditLogPeriod;