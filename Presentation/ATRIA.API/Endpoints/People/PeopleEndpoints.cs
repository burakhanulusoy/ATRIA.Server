using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.People;

// Kişiler (Şirket yönetimi > Kişiler). Sadece Müdür ve İK.
public static class PeopleEndpoints
{
    public static void MapPeopleEndpoints(this IEndpointRouteBuilder app)
    {
        var people = app.MapGroup("/api/people")
            .WithTags("People")
            .RequireAuthorization(Policies.ManagerOrHumanResources);

        // POST /api/people/drafts : yeni kişi taslağı
        people.MapPost("/drafts", async (CreatePersonDraftCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/people/{id}/personal-info : kişisel bilgiler sayfası
        people.MapGet("/{id:guid}/personal-info", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetPersonalInfoQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/people/personal-info : kişisel bilgileri güncelle (Id gövdede; departmanlardaki gibi)
        people.MapPut("/personal-info", async (UpdatePersonalInfoCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });
    }
}