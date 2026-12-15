using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Reports.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Reports;

// RAPORLAR: /api/reports. Kurallar: proje notları, "Raporlar modülü kararları (15 Aralık 2026)".
// Sadece mesai saatleri ve çalışma günleri sayılır. Dünden öncesi gece özetinden (ActivityDailySummary),
// bugün ham kayıtlardan okunur. Raporum, şirket raporu ve izin defteri sonraki adımlarda eklenecek.
public static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder reports = app.MapGroup("/api/reports")
            .WithTags("Reports")
            .RequireAuthorization(Policies.CompanyUser);

        // GET /api/reports/me/today
        // NE YAPAR: Bugünün akışı. Bugünkü mesai başından şu ana kadar dilimler (Aktif, Uzakta, Toplantıda,
        //           Görüşmede, Çevrimdışı) ve toplamlar. Hafta sonu, tatil ya da izinliyse isWorkDay false ve sebebi.
        // KİM: Sadece kişinin kendisi (yönetici ve müdür sadece günlük toplamları görür, 4. adım).
        // ANGULAR: Raporum sayfasının "Bugünün akışı" kartı; dakikada bir yeniden ister (canlı yayın yok).
        reports.MapGet("/me/today", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyTodayActivityQuery(), cancellationToken);
            return response.ToHttpResult();
        });
    }
}