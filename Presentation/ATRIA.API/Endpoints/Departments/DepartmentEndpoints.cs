using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Application.Features.Departments.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Departments;

// Departman uç noktaları. Endpoint'in tek görevi: isteği al → MediatR'a gönder → sonucu HTTP cevabına çevir.
// İş kuralı YOK; kurallar validator'da ve handler'da. Endpoint ince kalır.
public static class DepartmentEndpoints
{
    public static void MapDepartmentEndpoints(this IEndpointRouteBuilder app)
    {
        // Ortak adres: /api/departments. Sadece müdür ve İK (şirket yönetimi ekranı).
        // RequireAuthorization grubun TAMAMINA uygulanır; içindeki her endpoint bu kuralı alır.
        var departments = app.MapGroup("/api/departments")
            .WithTags("Departments")
            .RequireAuthorization(Policies.ManagerOrHumanResources);


        // GET /api/departments → şirketin departmanlarını listele
        departments.MapGet("", async (IMediator mediator) =>
        {
            var response = await mediator.Send(new GetDepartmentsQuery());

            // ToHttpResult: başarılıysa 200; hatalıysa ErrorType'a göre 400 / 403 / 404 / 409.
            return response.ToHttpResult();
        });

        // POST /api/departments → yeni departman ekle
        // CreateDepartmentCommand: isteğin gövdesindeki JSON'dan otomatik doldurulur.
        departments.MapPost("", async (CreateDepartmentCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        });

        // PUT /api/departments → departmanın adını ve kapasitesini güncelle
        // Id, isteğin gövdesinde geliyor (ZenBlog'daki update endpoint'leri gibi).
        departments.MapPut("", async (UpdateDepartmentCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        });

        // DELETE /api/departments/{id} → departmanı sil
        // {id}: adresin içindeki değer, "Guid id" parametresine otomatik gelir.
        // Örnek: DELETE /api/departments/0193a1b2-...
        departments.MapDelete("/{id:guid}", async (Guid id, IMediator mediator) =>
        {
            var response = await mediator.Send(new DeleteDepartmentCommand { Id = id });
            return response.ToHttpResult();
        });


        // PUT /api/departments/manager → departmanın yöneticisini değiştir
        departments.MapPut("/manager", async (ChangeDepartmentManagerCommand command, IMediator mediator) =>
        {
            var response = await mediator.Send(command);
            return response.ToHttpResult();
        });





    }
}