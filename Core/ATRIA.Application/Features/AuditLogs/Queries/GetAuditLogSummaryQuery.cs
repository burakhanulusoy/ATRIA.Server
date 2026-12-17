using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Results;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Queries;

// GET /api/audit-logs/summary?from=&to=: kartlar, günlük grafik, kategori dağılımı, işlem yapanlar ve uyarı bandı. Sadece müdür.
public record GetAuditLogSummaryQuery(DateOnly? From, DateOnly? To) : IRequest<BaseResult<AuditLogSummaryResult>>, IAuditLogPeriod;