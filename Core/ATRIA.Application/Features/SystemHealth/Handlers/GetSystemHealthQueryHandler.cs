using ATRIA.Application.Base;
using ATRIA.Application.Features.SystemHealth.Queries;
using ATRIA.Application.Features.SystemHealth.Results;
using ATRIA.Application.Features.SystemHealth.Services;
using MediatR;

namespace ATRIA.Application.Features.SystemHealth.Handlers;

// Servislere bakmaz, kayıtlı son sonuçları okur: sayfa hızlı açılır.
public class GetSystemHealthQueryHandler(SystemHealthReportBuilder reportBuilder)
    : IRequestHandler<GetSystemHealthQuery, BaseResult<SystemHealthResult>>
{
    public async Task<BaseResult<SystemHealthResult>> Handle(GetSystemHealthQuery request, CancellationToken cancellationToken)
    {
        return BaseResult<SystemHealthResult>.Success(await reportBuilder.BuildAsync(cancellationToken));
    }
}