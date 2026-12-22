using ATRIA.Application.Base;
using ATRIA.Application.Features.SystemHealth.Results;
using MediatR;

namespace ATRIA.Application.Features.SystemHealth.Commands;

// POST /api/admin/system-health/check ("Şimdi kontrol et")
public record CheckSystemHealthCommand : IRequest<BaseResult<SystemHealthResult>>;