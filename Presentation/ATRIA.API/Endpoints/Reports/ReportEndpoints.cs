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






        // GET /api/reports/people?search=ahmet
        // NE YAPAR: Şirket raporundaki "Kişisel raporlar, kişi ara". Sadece raporu açılabilecek kişiler (en fazla 50, ada göre):
        //           id, ad, ünvan, departman, kapatılmış mı. search boşsa ilk 50 kişi.
        // KİM: Müdür herkes (kapatılmış hesaplar dahil); departman yöneticisi yönettiği departmandaki açık hesaplar;
        //      İK ve çalışan 403.
        reports.MapGet("/people", async (string? search, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new SearchReportPeopleQuery(search), cancellationToken);
            return response.ToHttpResult();
        });



        // GET /api/reports/people/{id}?from=2026-12-01&to=2026-12-31
        // NE YAPAR: Yöneticinin kişi raporu. Raporum ile aynı hesap ve aynı cevap; Bugünün akışı yok.
        //           KVKK: izin türleri gizli (günlerde leaveType null, izin kartında sadece total).
        // KİM: Müdür herkes (kapatılmış hesaplar dahil); departman yöneticisi bugün yönettiği departmandaki açık hesaplar
        //      (değilse 403); İK ve çalışan 403. Kendi id'siyle herkes açabilir (izin türleri görünür). Taslak 404.
        // DÖNEM: Raporum ile aynı kurallar.
        reports.MapGet("/people/{id:guid}", async (Guid id, DateOnly? from, DateOnly? to, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetPersonReportQuery(id, from, to), cancellationToken);
            return response.ToHttpResult();
        });



        // GET /api/reports/people/{id}/pdf?from=2026-12-01&to=2026-12-31
        // NE YAPAR: Kişi raporunun PDF'i ("Çalışma Raporu"; altta "Hazırlayan: ad (rol), tarih saat").
        //           Sayfa düzeni Raporum PDF'iyle aynı. Dosya adı: Rapor_Ad_Soyad_baslangic_bitis.pdf
        // KİM: Kişi raporuyla aynı kural; izin türleri aynı şekilde gizli.
        reports.MapGet("/people/{id:guid}/pdf", async (Guid id, DateOnly? from, DateOnly? to, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetPersonReportPdfQuery(id, from, to), cancellationToken);
            return response.ToFileResult();
        });








        // GET /api/reports/company/pdf?from=2026-12-01&to=2026-12-31&departmentId=...
        // NE YAPAR: Şirket raporunun PDF'i (tasarımdaki ekranın aynısı). 1. sayfa: kapsam, kartlar, departman karşılaştırması;
        //           2. sayfa: ofis doluluğu, toplantı kapasitesi (sadece müdür), bekleyen izinler, şu an ofiste (indirme anına göre).
        //           Altta "Hazırlayan: ad (rol), tarih saat". Dosya adı: Sirket_Raporu_[Departman_]baslangic_bitis.pdf
        // KİM ve DÖNEM: şirket raporuyla aynı.
        reports.MapGet("/company/pdf", async (DateOnly? from, DateOnly? to, Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanyReportPdfQuery(from, to, departmentId), cancellationToken);
            return response.ToFileResult();
        });



        // GET /api/reports/company/excel?from=2026-12-01&to=2026-12-31&departmentId=...
        // NE YAPAR: Kişi bazında Excel, iki sayfa: "Kişiler" (kişi başına dönem toplamları, görevler, en altta toplam) ve
        //           "Günlük döküm" (kişi x gün, sadece rakamı olan günler). Süreler [s]:dd. İzin günü sadece toplam (tür yok).
        //           Müdürün dosyasında dönemde kaydı olan kapatılmış hesaplar da ("Ayrıldı").
        // KİM ve DÖNEM: şirket raporuyla aynı. Dosya adı: Sirket_Raporu_[Departman_]baslangic_bitis.xlsx
        reports.MapGet("/company/excel", async (DateOnly? from, DateOnly? to, Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanyReportExcelQuery(from, to, departmentId), cancellationToken);
            return response.ToFileResult();
        });





        // ---------- YILLIK İZİN DEFTERİ (sadece yıllık izin; hastalık ve mazeret girmez) ----------
        // Kararlar: proje notları, "İzin defteri kararları (16 Aralık 2026)". year boşsa bu yıl; gelecek yıl 400;
        // kişinin Atria'ya eklendiği yıldan öncesi 400. Bakiye İzinlerim ve İK ekranıyla aynı hesap (LeaveBalanceService).

        // GET /api/reports/leave-ledger/me/pdf?year=2026
        // NE YAPAR: Çalışanın kendi "Yıllık İzin Kayıt Belgesi": kişi bilgisi (T.C. maskeli), bakiye, düzeltmeler,
        //           izin kayıtları (başlama, bitiş, işe dönüş, gün, onay), imza alanları. KİM: herkes, kendi defteri.
        reports.MapGet("/leave-ledger/me/pdf", async (int? year, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyLeaveLedgerPdfQuery(year), cancellationToken);
            return response.ToFileResult();
        });

        // GET /api/reports/leave-ledger/{userId}/pdf?year=2026
        // KİM: İK ve müdür (kapatılmış hesaplar dahil, taslak 404); diğerleri 403.
        reports.MapGet("/leave-ledger/{userId:guid}/pdf", async (Guid userId, int? year, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveLedgerPdfQuery(userId, year, null), cancellationToken);
            return response.ToFileResult();
        });

        // GET /api/reports/leave-ledger/pdf?year=2026&departmentId=...
        // NE YAPAR: Toplu defter (yıl sonu arşivi): departman ya da bütün şirket, her kişi yeni sayfadan. KİM: İK ve müdür.
        reports.MapGet("/leave-ledger/pdf", async (int? year, Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveLedgerPdfQuery(null, year, departmentId), cancellationToken);
            return response.ToFileResult();
        });

        // GET /api/reports/leave-ledger/excel?year=2026&departmentId=...
        // NE YAPAR: "Özet" (kişi başına bakiye) ve "İzin kayıtları" (her onaylı yıllık izin). KİM: İK ve müdür.
        reports.MapGet("/leave-ledger/excel", async (int? year, Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveLedgerExcelQuery(year, departmentId), cancellationToken);
            return response.ToFileResult();
        });











    }
}