using ATRIA.API.Extensions;
using ATRIA.Application.Features.WorkTasks.Commands;
using ATRIA.Application.Features.WorkTasks.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.WorkTasks;

// GÖREVLER: /api/tasks
// Grubun tamamı giriş yapmış ve bir şirkete bağlı kullanıcılar için (CompanyUser).
// Her kişi sadece KENDİ görevlerini görür ve değiştirir; başkasının görevi 404 döner.
public static class WorkTaskEndpoints
{
    public static void MapWorkTaskEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder tasks = app.MapGroup("/api/tasks")
            .RequireAuthorization("CompanyUser");

        // POST /api/tasks
        // NE YAPAR: Giriş yapan kişiye kişisel görev ekler. Bitiş tarihi zorunlu, bugün ya da sonrası.
        // KİM: Her çalışan (sadece kendisi için).
        // ANGULAR: "Görevlerim" > "Kişisel görev ekle" penceresi.
        // GÖVDE: { "title": "Sunumu hazırla", "note": "Müşteri toplantısı için", "dueDate": "2026-12-18" }
        tasks.MapPost("", async (PersonalTaskBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CreatePersonalTaskCommand(body.Title, body.Note, body.DueDate), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/tasks/{id}
        // NE YAPAR: Tek görev (başlık, not, bitiş, durum, gecikti mi).
        // KİM: Görevin sahibi.
        // ANGULAR: Görevlerim > takvimde ya da listede göreve tıklayınca açılan kart.
        tasks.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetTaskQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/tasks/{id}
        // NE YAPAR: Kişisel görevin başlığını, notunu ya da bitiş tarihini değiştirir.
        //           Tarih değişiyorsa yeni tarih bugün ya da sonrası olmalı. Toplantı görevleri değiştirilemez (409).
        // KİM: Görevin sahibi.
        // ANGULAR: Görev kartındaki "Düzenle".
        tasks.MapPut("/{id:guid}", async (Guid id, PersonalTaskBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new UpdatePersonalTaskCommand(id, body.Title, body.Note, body.DueDate), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/tasks/{id}
        // NE YAPAR: Kişisel görevi siler (soft delete). Toplantı görevleri silinemez (409).
        // KİM: Görevin sahibi.
        // ANGULAR: Görev kartındaki "Sil".
        tasks.MapDelete("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DeletePersonalTaskCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/tasks/{id}/done
        // NE YAPAR: "Yaptım". Kişisel görev doğrudan Yapıldı olur. (Toplantı görevi Toplantılar modülünde onaya gidecek.)
        // KİM: Görevin sahibi.
        // ANGULAR: Görev kartındaki "Yaptım" düğmesi; kişisel görevde onay kutusu.
        tasks.MapPost("/{id:guid}/done", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CompleteTaskCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/tasks/{id}/reopen
        // NE YAPAR: "Yaptım'ı geri al": kişisel görev tekrar Yapılacak olur.
        // KİM: Görevin sahibi.
        // ANGULAR: Yapıldı görevin kartındaki "Geri al"; kişisel görevde onay kutusunun işaretini kaldırmak.
        tasks.MapPost("/{id:guid}/reopen", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ReopenTaskCommand(id), cancellationToken);
            return response.ToHttpResult();
        });
    }

    // İstek gövdesi (ekleme ve düzenleme aynı alanları kullanır)
    public record PersonalTaskBody(string Title, string? Note, DateOnly DueDate);
}