using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.MeetingSummaries.Commands;
using ATRIA.Application.Features.MeetingSummaries.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Meetings;

// TOPLANTI ÖZETİ (onaylı MeetingSummary ve MeetingSummaryStates tasarımları).
// Özet tutanağın içinde de gelir (GET /api/meetings/{id}/minutes → summary); düzeltme, paylaşma ve yeniden deneme burada.
// Yöneticinin düğmeleri summary.owner'a göre: canEdit, canRetry, absentees. Özet değişince SignalR MeetingNotesChanged gelir.
public static class MeetingSummaryEndpoints
{
    public static void MapMeetingSummaryEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder summary = app.MapGroup("/api/meetings/{id:guid}/summary")
            .WithTags("Meetings")
            .RequireAuthorization(Policies.CompanyUser);


        // GET /api/meetings/{id}/summary
        // NE YAPAR: Sadece özet: toplantının adı, tarihi, yöneticisi ve özetin bölümleri. Tutanak ve görevler dönmez.
        // KİM: Tutanağı görebilen herkes ve özeti paylaşılan kişi. Diğerlerine 404.
        // ANGULAR: Asistan'daki "Özeti oku" düğmesi (action.kind OpenMeetingSummary).
        summary.MapGet("", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMeetingSummaryQuery(id), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/meetings/{id}/summary
        // GÖVDE: { "overview": "...", "decisions": ["..."], "topics": ["..."], "openIssues": ["..."] }
        // NE YAPAR: Özeti düzeltir. Dört bölüm birlikte gelir, boş satır silinmiş sayılır. Eski hâli saklanmaz.
        //           Tutanak, PDF ve sohbetteki kartlar güncellenir, yeni mesaj gitmez. 24 saat dolduysa 409.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: "Düzelt" penceresindeki "Kaydet". Süre owner.editUntil'de yazar.
        summary.MapPut("", async (Guid id, EditSummaryBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(
                new EditMeetingSummaryCommand(id, body.Overview, body.Decisions, body.Topics, body.OpenIssues), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/meetings/{id}/summary/share   gövde: { "userIds": ["...", "..."] }
        // NE YAPAR: Özeti davet edilip gelmeyenlerle paylaşır; onlara Asistan'dan mesaj gider. Geri alınmaz.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: "Gelmeyenlerle paylaş" penceresi. Liste owner.absentees; sharedAt dolu olanlarla zaten paylaşılmıştır.
        summary.MapPost("/share", async (Guid id, ShareSummaryBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ShareMeetingSummaryCommand(id, body.UserIds), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/meetings/{id}/summary/retry   (gövde yok)
        // NE YAPAR: Çıkarılamayan özeti yeniden dener; status yine Preparing olur. Konuşma metni silindiyse 409.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: "Yeniden dene" düğmesi, owner.canRetry true iken.
        summary.MapPost("/retry", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RetryMeetingSummaryCommand(id), cancellationToken);
            return response.ToHttpResult();
        });
    }

    public record EditSummaryBody(string? Overview, List<string>? Decisions, List<string>? Topics, List<string>? OpenIssues);
    public record ShareSummaryBody(List<Guid>? UserIds);
}