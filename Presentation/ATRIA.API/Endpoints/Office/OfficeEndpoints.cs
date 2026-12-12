using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Office.Commands;
using ATRIA.Application.Features.Office.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Office;

// Ofis: şirketteki HERKESE açık (CompanyUser). Düzen kaydetme yetkisi handler'da kontrol edilir.
public static class OfficeEndpoints
{
    public static void MapOfficeEndpoints(this IEndpointRouteBuilder app)
    {
        var office = app.MapGroup("/api/office")
            .WithTags("Office")
            .RequireAuthorization(Policies.CompanyUser);

        // GET /api/office : bütün katlar, gruplar, kişiler, durumlar
        office.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetOfficeQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/office/layout : katın düzenini kaydet
        office.MapPut("/layout", async (SaveFloorLayoutCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });



        // PUT /api/office/status : kendi durumunu seç (gövde: { "status": 2 })
        office.MapPut("/status", async (SetMyStatusCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });










    }
}