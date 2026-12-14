using ATRIA.API.Extensions;
using ATRIA.Application.Contracts.Persistence.Models;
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




        // =====================================================================
        // GÖREVLERİM
        // =====================================================================

        // GET /api/tasks/mine?filter=Overdue&page=1
        // NE YAPAR: Giriş yapan kişinin görevleri, 10'arlı sayfa. filter: ToDo, AwaitingApproval, Overdue, Done (boş = hepsi).
        //           Açık görevler önce ve en yakın bitiş üstte; Done filtresinde en yeni üstte.
        // KİM: Her çalışan (sadece kendi görevleri).
        // ANGULAR: Görevlerim > "Liste" görünümü ve üstteki Hepsi/Yapılacak/Onay bekliyor/Gecikti/Yapıldı filtreleri.
        tasks.MapGet("/mine", async (WorkTaskFilter? filter, int? page, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyTasksQuery(filter, page), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/tasks/mine/summary
        // NE YAPAR: Filtrelerin sayıları: toDo, awaitingApproval, overdue, done ve total (Hepsi).
        // KİM: Her çalışan.
        // ANGULAR: Görevlerim > filtre düğmelerinin yanındaki sayılar ("Gecikti 2").
        tasks.MapGet("/mine/summary", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyTaskSummaryQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/tasks/mine/calendar?year=2026&month=12
        // NE YAPAR: O ay biten bütün görevler (yapılanlar dahil), bitiş tarihine göre sıralı.
        // KİM: Her çalışan.
        // ANGULAR: Görevlerim > "Takvim" görünümü: her görev dueDate gününe düşer; renk status ve isOverdue'dan,
        //          işaret (yuvarlak/kare) kind'dan. Günde ikiden fazlaysa "+N görev daha".
        tasks.MapGet("/mine/calendar", async (int year, int month, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyTaskCalendarQuery(year, month), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // TEK GÖREV
        // =====================================================================


        // =====================================================================
        // GÖREV ONAYI VE EKİBİN GÖREVLERİ (toplantı görevleri)
        // Kim onaylar: kişinin departman yöneticisi > yoksa görevi veren > o da aktif değilse müdür.
        // Müdürün ve departman yöneticisinin kendi görevinde onay yok. Onaylayıcı her seferinde o anki duruma göre hesaplanır.
        // =====================================================================

        // GET /api/tasks/approvals
        // NE YAPAR: Onayımı bekleyen toplantı görevleri (eskiden yeniye); completedLate: bitiş tarihinden sonra mı "Yaptım" dedi.
        // KİM: Onaylayıcı olan herkes (kimseyi beklemiyorsa boş liste).
        // ANGULAR: "Onay bekleyen görevler" listesi ve menüdeki sayaç (liste uzunluğu); TaskApprovalsChanged gelince yenilenir.
        tasks.MapGet("/approvals", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetTaskApprovalsQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/tasks/{id}/approve
        // NE YAPAR: Onaylar: görev "Yapıldı" olur ve geri açılmaz. Görevin sahibine SignalR TaskReviewed gider.
        // KİM: Görevin şu anki onaylayıcısı.
        // ANGULAR: Onay bekleyen görevler listesindeki "Onayla".
        tasks.MapPost("/{id:guid}/approve", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ApproveTaskCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/tasks/{id}/return
        // NE YAPAR: Onaylamaz (not zorunlu): görev tekrar "Yapılacak" olur, not görev kartında (reviewNote) durur,
        //           kişiye SignalR TaskReviewed gider.
        // KİM: Görevin şu anki onaylayıcısı.
        // ANGULAR: Onay bekleyen görevler listesindeki "Onaylama" (not penceresiyle).
        // GÖVDE: { "note": "Sunumdaki rakamları güncelle" }
        tasks.MapPost("/{id:guid}/return", async (Guid id, ReturnTaskBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ReturnTaskCommand(id, body.Note), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/tasks/team?departmentId=...&filter=Overdue&page=1
        // NE YAPAR: Ekibin toplantı görevleri, 10'arlı sayfa (filtre ve sıralama Görevlerim'le aynı).
        //           Departman yöneticisi kendi departmanını, müdür bütün departmanları görür (departmentId ile süzer).
        // KİM: Departman yöneticileri ve müdür (diğerleri 403; kişisel görevler hiç görünmez).
        // ANGULAR: "Ekibin görevleri" sayfası; müdürde departman seçici.
        tasks.MapGet("/team", async (Guid? departmentId, WorkTaskFilter? filter, int? page, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetTeamTasksQuery(departmentId, filter, page), cancellationToken);
            return response.ToHttpResult();
        });







    }

    // İstek gövdesi (ekleme ve düzenleme aynı alanları kullanır)
    public record PersonalTaskBody(string Title, string? Note, DateOnly DueDate);
    public record ReturnTaskBody(string Note);
}