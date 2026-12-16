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


        // GET /api/reports/me?from=2026-12-01&to=2026-12-31
        // NE YAPAR: Raporum. Dönemin kartları (aktif, uzakta, toplantı, görüşme, önceki dönemle karşılaştırma),
        //           günlük döküm (her gün, türüyle), katıldığı toplantılar, dönemdeki izin günleri ve görevler.
        // DÖNEM: Boşsa bu ay. En fazla 12 ay. Bitiş bugünden sonraysa rakamlar bugüne kadar (görev cümlesi dönemin tamamı).
        //        Tam takvim ayında "önceki dönem" bir önceki ay; diğerlerinde aynı uzunlukta hemen önceki dönem.
        // KİM: Sadece kişinin kendisi (yönetici ve müdür kişinin raporunu 4. adımdaki uçtan görür).
        // ANGULAR: Raporum sayfası (Haftalık / Aylık / Özel aralık). Yıllık izin kartı: /api/leaves/balance ve /mine/summary.
        reports.MapGet("/me", async (DateOnly? from, DateOnly? to, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyReportQuery(from, to), cancellationToken);
            return response.ToHttpResult();
        });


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



        // GET /api/reports/me/pdf?from=2026-12-01&to=2026-12-31
        // NE YAPAR: Raporum'un PDF'i ("Kişisel Çalışma Raporu"). 1. sayfa: kişi bilgisi, kartlar ve grafik;
        //           sonraki sayfalar: döküm tablosu, toplantılar, görevler. Bugünün akışı girmez.
        //           31 güne kadar günlük, 6 aya kadar haftalık, daha uzun dönemde aylık (grafik ve tablo).
        // DÖNEM: Raporum ile aynı kurallar. Dosya adı: Raporum_Ad_Soyad_baslangic_bitis.pdf
        // KİM: Sadece kişinin kendisi.
        // ANGULAR: Raporum sayfasındaki "PDF indir" (ekranda seçili dönemle).
        reports.MapGet("/me/pdf", async (DateOnly? from, DateOnly? to, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyReportPdfQuery(from, to), cancellationToken);
            return response.ToFileResult();
        });



        // GET /api/reports/company?from=2026-12-01&to=2026-12-31&departmentId=...
        // NE YAPAR: Şirket raporu (onaylı tasarım). Kartlar, departman karşılaştırması, şu an ofiste, bekleyen izinler,
        //           ofis doluluğu (son 4 hafta, gün x saat) ve toplantı kapasitesi (sadece müdür).
        // KİM: Müdür bütün şirket (departmentId ile süzer); departman yöneticisi sadece kendi departmanı (başka
        //      departman isterse 403); İK ve çalışan 403.
        // DÖNEM: Raporum ile aynı kurallar (boşsa bu ay, en fazla 12 ay).
        reports.MapGet("/company", async (DateOnly? from, DateOnly? to, Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanyReportQuery(from, to, departmentId), cancellationToken);
            return response.ToHttpResult();
        });
















    }
}