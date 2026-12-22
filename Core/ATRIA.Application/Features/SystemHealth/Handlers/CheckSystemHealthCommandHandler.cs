using ATRIA.Application.Base;
using ATRIA.Application.Features.SystemHealth.Commands;
using ATRIA.Application.Features.SystemHealth.Helpers;
using ATRIA.Application.Features.SystemHealth.Results;
using ATRIA.Application.Features.SystemHealth.Services;
using MediatR;

namespace ATRIA.Application.Features.SystemHealth.Handlers;

// "Şimdi kontrol et": bütün servislere bakar (en fazla 10 saniye), güncel sayfayı döner. Dakikada bir.
public class CheckSystemHealthCommandHandler(SystemHealthMonitor monitor, SystemHealthReportBuilder reportBuilder)
    : IRequestHandler<CheckSystemHealthCommand, BaseResult<SystemHealthResult>>
{
    public async Task<BaseResult<SystemHealthResult>> Handle(CheckSystemHealthCommand request, CancellationToken cancellationToken)
    {
        if (!await monitor.TryRunAsync(SystemHealthRules.ManualCheckGap, cancellationToken))
        {
            return BaseResult<SystemHealthResult>.Conflict("Servisler az önce kontrol edildi. Bir dakika sonra tekrar deneyin.");
        }

        return BaseResult<SystemHealthResult>.Success(await reportBuilder.BuildAsync(cancellationToken));
    }
}