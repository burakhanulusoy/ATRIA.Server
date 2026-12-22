using ATRIA.Application.Base;
using ATRIA.Application.Features.SecurityMonitoring.Results;
using MediatR;

namespace ATRIA.Application.Features.SecurityMonitoring.Queries;

// GET /api/admin/security?period=   (24h, 7d, 30d; boşsa 7d)
public record GetSecurityOverviewQuery(string? Period) : IRequest<BaseResult<SecurityOverviewResult>>;