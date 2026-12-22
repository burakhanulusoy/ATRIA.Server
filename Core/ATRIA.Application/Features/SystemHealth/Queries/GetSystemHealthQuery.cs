using ATRIA.Application.Base;
using ATRIA.Application.Features.SystemHealth.Results;
using MediatR;

namespace ATRIA.Application.Features.SystemHealth.Queries;

// GET /api/admin/system-health
public record GetSystemHealthQuery : IRequest<BaseResult<SystemHealthResult>>;