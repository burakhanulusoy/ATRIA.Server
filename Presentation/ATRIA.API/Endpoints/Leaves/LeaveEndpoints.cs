using ATRIA.API.Extensions;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.API.Endpoints.Leaves;

// İZİNLER: /api/leaves
// Grubun tamamı giriş yapmış ve bir şirkete bağlı kullanıcılar için (CompanyUser).
// Sadece müdür ve İK'ya açık olanlar ayrıca ManagerOrHumanResources ile işaretli.
public static class LeaveEndpoints
{
    public static void MapLeaveEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder leaves = app.MapGroup("/api/leaves")
            .RequireAuthorization("CompanyUser");

        // =====================================================================
        // İZİN TALEPLERİ
        // =====================================================================

        // POST /api/leaves
        // NE YAPAR: Giriş yapan çalışan için yeni izin talebi açar. Gün sayısını hesaplar, çakışmayı ve bakiyeyi
        //           kontrol eder, talebi ilk onay adımına (departman yöneticisi ya da doğrudan İK) gönderir.
        // KİM: Her çalışan (sadece kendisi için).
        // ANGULAR: "İzinlerim" > "Yeni talep" penceresinin Gönder düğmesi.
        // GÖVDE: { "type": "Annual", "startDate": "2027-03-15", "endDate": "2027-03-19", "halfDay": null, "reason": "..." }
        leaves.MapPost("", async (CreateLeaveRequestBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CreateLeaveRequestCommand(body.Type, body.StartDate, body.EndDate, body.HalfDay, body.Reason), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/balance?year=2027
        // NE YAPAR: Giriş yapan kişinin o yılki yıllık izin hakkı, kullanılan, bekleyen, kalan ve mazeret durumu.
        // KİM: Her çalışan (sadece kendi bakiyesi).
        // ANGULAR: "İzinlerim" sayfasındaki hak çubuğu; "Yeni talep" penceresinde kalan günü göstermek.
        leaves.MapGet("/balance", async (int? year, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyLeaveBalanceQuery(year ?? DateTime.UtcNow.Year), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/days?startDate=2027-10-25&endDate=2027-10-29&halfDay=Morning
        // NE YAPAR: Talep göndermeden ÖN HESAP: aralıktaki iş günü sayısı ve aradaki tatiller. Hiçbir şey kaydetmez.
        // KİM: Her çalışan.
        // ANGULAR: "Yeni talep" penceresinde tarih seçilince "4,5 iş günü · 28 Ekim arife" bilgisi.
        leaves.MapGet("/days", async (DateOnly startDate, DateOnly endDate, HalfDayPart? halfDay, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveDaysQuery(startDate, endDate, halfDay), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/leaves/advice?startDate=2027-01-12&endDate=2027-01-14
        // NE YAPAR: Göndermeden önce bilinmesi gerekenler: o tarihlerde biten görevlerin ve departmandan izinliler.
        //           Hiçbir şey kaydetmez, talebi engellemez. notes boşsa kutu gösterilmez.
        // KİM: Her çalışan (kendi görevleri; iş arkadaşı için sadece ad ve tarih).
        // ANGULAR: "Yeni talep" penceresinde tarih seçilince "Göndermeden önce bilmen gerekenler" kutusu.
        leaves.MapGet("/advice", async (DateOnly startDate, DateOnly endDate, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new PreviewLeaveAdviceQuery(startDate, endDate), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // LİSTELER VE TAKVİM
        // =====================================================================

        // GET /api/leaves/mine?year=2027&type=Annual&status=Approved&page=1
        // NE YAPAR: Giriş yapan kişinin talepleri, 10'arlı sayfa, en yeni üstte. Filtreler isteğe bağlı.
        // KİM: Her çalışan (sadece kendi talepleri).
        // ANGULAR: "Tüm taleplerim" tablosu (tarih, tür, gün, durum) ve yıl/tür/durum filtreleri.
        leaves.MapGet("/mine", async (int? year, LeaveType? type, LeaveStatus? status, int? page, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyLeavesQuery(year, type, status, page), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/mine/summary
        // NE YAPAR: Bekleyenler, önümüzdeki onaylı izinler ve son 30 günde reddedilenler; her grupta en fazla 3 kart + toplam.
        // KİM: Her çalışan.
        // ANGULAR: "İzinlerim" sağ paneli ("+N talep daha" = totalCount - items.length).
        leaves.MapGet("/mine/summary", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyLeaveSummaryQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/mine/calendar?year=2027&month=3
        // NE YAPAR: O ayın kendi izinleri + departmandan onaylı izinliler (KVKK: iş arkadaşı için sadece ad ve tarih).
        // KİM: Her çalışan.
        // ANGULAR: "İzinlerim" takvimi (onaylı yeşil, bekleyen sarı çizgili, departmandan izinliler pembe ve isimli).
        leaves.MapGet("/mine/calendar", async (int year, int month, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMyLeaveCalendarQuery(year, month), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/approvals?departmentId=...
        // NE YAPAR: Giriş yapan kişinin ONAYINI bekleyen talepler, en eski üstte. departmentId ile süzülebilir (İK).
        // KİM: Onaylayıcılar (departman yöneticisi, İK, İK yoksa müdür). Diğerleri boş liste alır.
        // ANGULAR: "İzin onayları" > Liste görünümü, soldaki bekleyen talepler; menüdeki bekleyen sayısı.
        leaves.MapGet("/approvals", async (Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetPendingApprovalsQuery(departmentId), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/calendar?year=2027&month=3&departmentId=...
        // NE YAPAR: Ayın ekip tablosu: kişiler, izin çubukları (waitingForMe ile) ve her gün izinli/bekleyen sayısı.
        // KİM: İK ve müdür (bütün şirket, departman filtresi); departman yöneticisi (sadece kendi departmanı). Diğerleri 403.
        // ANGULAR: "İzin onayları" > Takvim görünümü.
        leaves.MapGet("/calendar", async (int year, int month, Guid? departmentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveCalendarQuery(year, month, departmentId), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/{id}
        // NE YAPAR: Talep detayı: çalışan, adımlar (kim, hangi rolle, ne zaman, notu), bakiye ve düğme izinleri
        //           (canDecide, canCancel, canShorten).
        // KİM: Talep sahibi, departman yöneticisi, şu anki onaylayıcı, İK ve müdür. Diğerleri 404.
        // ANGULAR: Talep kartı / sağdaki detay paneli / takvimde çubuğa tıklayınca açılan kart.
        leaves.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveDetailQuery(id), cancellationToken);
            return response.ToHttpResult();
        });




        // GET /api/leaves/{id}/advice
        // NE YAPAR: Karar vermeden önce bakılacaklar (tone: Good, Info, Warning). Yönetici adımında departmanın günlük
        //           tablosu da gelir (table); İK adımında hak, tatil, başka talep ve şirket geneli kontrolleri.
        // KİM: Talebin şu anki onaylayıcısı. Diğerleri 404.
        // ANGULAR: İzin onayları > sağdaki detayda "Atria Asistan" kutusu.
        leaves.MapGet("/{id:guid}/advice", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveAdviceQuery(id), cancellationToken);
            return response.ToHttpResult();
        });


        // =====================================================================
        // ONAY VE RET
        // Kimin karar verebileceğini handler belirler (LeaveApproverResolver); buradaki policy sadece CompanyUser.
        // Neden policy'de rol yok? Departman yöneticisi rolü olmayan biri de onaylayıcı olabilir
        // (İK yoksa müdür), rolü olan biri de olmayabilir (başka departmanın talebi). Kural talebe bağlı.
        // =====================================================================

        // POST /api/leaves/{id}/approve
        // NE YAPAR: Talebi bulunduğu adımda onaylar. Yönetici adımındaysa İK'ya geçer; İK adımındaysa izin kesinleşir.
        //           Talep sahibine, sonraki onaylayıcılara (ve İK onayında departman yöneticisine) e-posta ve canlı sinyal gider.
        // KİM: O adımın onaylayıcısı. Yönetici adımında talep sahibinin departman yöneticisi; İK adımında talep sahibi
        //      dışındaki İK çalışanları, başka aktif İK yoksa müdür.
        // ANGULAR: "İzin onayları" > liste görünümünde sağdaki talep detayı ya da takvimde çubuğa tıklayınca açılan kart > "Onayla".
        // GÖVDE (isteğe bağlı): { "note": "Kolay gelsin, devir teslimi Ayşe'ye yap." }
        // CEVAPLAR: 200 güncel talep | 403 sizin adımınız değil / kendi talebiniz | 404 talep yok | 409 talep artık sizde değil
        leaves.MapPost("/{id:guid}/approve", async (Guid id, ApproveLeaveBody? body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideLeaveRequestCommand(id, Approve: true, body?.Note), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/leaves/{id}/reject
        // NE YAPAR: Talebi bulunduğu adımda reddeder (talep kapanır). Çalışana reddedenin adı, rolü ve gerekçesiyle e-posta gider.
        // KİM: approve ile aynı.
        // ANGULAR: Aynı kartta "Reddet" > gerekçe penceresi (gerekçe zorunlu) > "Reddet".
        // GÖVDE: { "reason": "Bu tarihlerde proje teslimi var, bir hafta sonrası için tekrar talep açın." }
        leaves.MapPost("/{id:guid}/reject", async (Guid id, RejectLeaveBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideLeaveRequestCommand(id, Approve: false, body.Reason), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // İPTAL VE KISALTMA
        // =====================================================================

        // POST /api/leaves/{id}/cancel
        // NE YAPAR: Talebi iptal eder. Bakiye kendiliğinden düzelir (iptal edilen talep sayılmaz).
        // KİM: Talep sahibi: bekleyen talebi (geri çekme) ve onaylı ama başlamamış izni; açıklama isteğe bağlı.
        //      İK: onaylı ve başlamış izni; gerekçe zorunlu. (İK yoksa müdür; kimse kendi talebinde İK yetkisi kullanamaz.)
        // ANGULAR: "İzinlerim" > talep kartı > "Geri çek" / "İptal et"; İK ekranında başlamış iznin kartı > "İptal et".
        // GÖVDE: { "reason": "Planım değişti." }  (talep sahibi için gövde boş da olabilir)
        leaves.MapPost("/{id:guid}/cancel", async (Guid id, CancelLeaveBody? body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CancelLeaveRequestCommand(id, body?.Reason), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/leaves/{id}/shorten
        // NE YAPAR: Başlamış bir iznin bitiş tarihini öne çeker, gün sayısını yeniden hesaplar. Çalışana e-posta gider.
        // KİM: İK (talep sahibi dışındaki; İK yoksa müdür).
        // ANGULAR: İK "İzin onayları" takvimi > başlamış iznin kartı > "Kısalt" > yeni bitiş tarihi + gerekçe.
        // GÖVDE: { "endDate": "2027-03-17", "reason": "Çalışan iki gün erken döndü." }
        leaves.MapPost("/{id:guid}/shorten", async (Guid id, ShortenLeaveBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ShortenLeaveRequestCommand(id, body.EndDate, body.Reason), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // TALEP BELGESİ (rapor, mazeret belgesi)
        // =====================================================================

        // POST /api/leaves/{id}/document   (form-data, alan adı: "file")
        // NE YAPAR: Talebe belge ekler (PDF/JPG/PNG, en fazla 10 MB). Varsa eski belgenin yerine geçer.
        //           Reddedilen ya da iptal edilen talebe eklenemez.
        // KİM: Sadece talep sahibi.
        // ANGULAR: "Yeni talep" penceresi (talep oluştuktan hemen sonra) ve talep kartındaki "Belge ekle".
        leaves.MapPost("/{id:guid}/document", async (Guid id, IFormFile file, IMediator mediator, CancellationToken cancellationToken) =>
        {
            await using Stream stream = file.OpenReadStream();
            var response = await mediator.Send(new UploadLeaveDocumentCommand(id, stream, file.FileName, file.ContentType, file.Length), cancellationToken);
            return response.ToHttpResult();
        }).DisableAntiforgery();   // JWT ile çalışan API; form koruma jetonu (antiforgery) gerekmiyor

        // GET /api/leaves/{id}/document
        // NE YAPAR: Belgenin 5 dakikalık açma bağlantısını verir.
        // KİM: Talep sahibi ve İK her türde; müdür ve kişinin departman yöneticisi hastalık DIŞINDAKİ türlerde.
        // ANGULAR: Talep kartındaki belge adına tıklanınca yeni sekmede açar.
        leaves.MapGet("/{id:guid}/document", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveDocumentQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/leaves/{id}/document
        // NE YAPAR: Belgeyi kaldırır (S3'ten de silinir). Sadece talep onay beklerken.
        // KİM: Sadece talep sahibi.
        // ANGULAR: Talep kartındaki belgenin yanındaki "Kaldır".
        leaves.MapDelete("/{id:guid}/document", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveLeaveDocumentCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // =====================================================================
        // ŞİRKET TATİLLERİ
        // =====================================================================

        // GET /api/leaves/holidays?year=2027
        // NE YAPAR: Şirketin o yılki tatil günlerini tarih sırasıyla listeler.
        // KİM: Her çalışan (takvimde tatiller herkese görünür).
        // ANGULAR: İzin takvimleri (tatil günleri gri); şirket ayarlarındaki "Tatiller" listesi.
        leaves.MapGet("/holidays", async (int? year, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetHolidaysQuery(year ?? DateTime.UtcNow.Year), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/leaves/holidays
        // NE YAPAR: Tek bir tatil günü ekler (dinî bayramlar, şirkete özel tatiller). Aynı gün ikinci kez eklenemez.
        // KİM: Müdür ve İK.
        // ANGULAR: Şirket ayarları > Tatiller > "Tatil ekle".
        // GÖVDE: { "date": "2027-03-20", "name": "Ramazan Bayramı 1. gün", "isHalfDay": false }
        leaves.MapPost("/holidays", async (HolidayBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CreateHolidayCommand(body.Date, body.Name, body.IsHalfDay), cancellationToken);
            return response.ToHttpResult();
        }).RequireAuthorization("ManagerOrHumanResources");

        // PUT /api/leaves/holidays/{id}
        // NE YAPAR: Tatilin tarihini, adını ya da yarım gün bilgisini değiştirir. Geçmiş taleplerin gün sayısı değişmez.
        // KİM: Müdür ve İK.
        // ANGULAR: Şirket ayarları > Tatiller > satırdaki "Düzenle".
        leaves.MapPut("/holidays/{id:guid}", async (Guid id, HolidayBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new UpdateHolidayCommand(id, body.Date, body.Name, body.IsHalfDay), cancellationToken);
            return response.ToHttpResult();
        }).RequireAuthorization("ManagerOrHumanResources");

        // DELETE /api/leaves/holidays/{id}
        // NE YAPAR: Tatili siler (soft delete). Geçmiş taleplerin gün sayısı değişmez.
        // KİM: Müdür ve İK.
        // ANGULAR: Şirket ayarları > Tatiller > satırdaki "Sil".
        leaves.MapDelete("/holidays/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DeleteHolidayCommand(id), cancellationToken);
            return response.ToHttpResult();
        }).RequireAuthorization("ManagerOrHumanResources");

        // POST /api/leaves/holidays/turkey?year=2027
        // NE YAPAR: Türkiye'nin tarihi sabit resmî tatillerini (ve 28 Ekim arifesini) o yıla ekler.
        //           O tarihte zaten kayıt varsa atlar; iki kez basmak sorun olmaz.
        // KİM: Müdür ve İK.
        // ANGULAR: Şirket ayarları > Tatiller > "Türkiye'nin resmî tatillerini ekle".
        leaves.MapPost("/holidays/turkey", async (int year, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new AddTurkeyHolidaysCommand(year), cancellationToken);
            return response.ToHttpResult();
        }).RequireAuthorization("ManagerOrHumanResources");


        // =====================================================================
        // BAKİYE DÜZELTMESİ VE AYRINTISI
        // =====================================================================

        // POST /api/leaves/balance-adjustments
        // NE YAPAR: Bir çalışanın yıllık izin bakiyesine tek seferlik, gerekçeli düzeltme (+/-) yazar. Silinmez;
        //           yanlışlık ters bir düzeltmeyle kapatılır. Bakiye eksiye düşemez. Çalışana e-posta ve canlı sinyal gider.
        // KİM: İK (talep sahibi dışındaki; İK yoksa müdür). Kimse kendi bakiyesini düzeltemez.
        // ANGULAR: İK > kişinin izin bakiyesi kartı > "Bakiye düzelt" penceresi (yıl, gün, gerekçe).
        // GÖVDE: { "userId": "...", "year": 2026, "days": 12, "reason": "Eski sistemden açılış bakiyesi" }
        leaves.MapPost("/balance-adjustments", async (AdjustLeaveBalanceCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/leaves/balance/{userId}?year=2027
        // NE YAPAR: Bakiye (hak, devir, düzeltmeler, kullanılan, kalan) + o yılın düzeltmeleri + yıllık hak değişiklikleri.
        // KİM: İK ve müdür (herkesinkini), çalışan (kendisininkini). Diğerleri 404.
        // ANGULAR: İK > kişinin izin bakiyesi kartı ve "Bakiye geçmişi"; "İzinlerim" > bakiye kartının ayrıntısı.
        leaves.MapGet("/balance/{userId:guid}", async (Guid userId, int? year, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetLeaveBalanceDetailQuery(userId, year ?? DateTime.UtcNow.Year), cancellationToken);
            return response.ToHttpResult();
        });

    }

    // ---------- İSTEK GÖVDELERİ ----------
    public record CreateLeaveRequestBody(LeaveType Type, DateOnly StartDate, DateOnly EndDate, HalfDayPart? HalfDay, string? Reason);
    public record HolidayBody(DateOnly Date, string Name, bool IsHalfDay);

    public record ApproveLeaveBody(string? Note);       // Onay notu, isteğe bağlı
    public record RejectLeaveBody(string? Reason);      // Ret gerekçesi; zorunluluğu validator kontrol eder (Türkçe mesaj için)

    public record CancelLeaveBody(string? Reason);      // İptal açıklaması (İK için zorunlu, handler kontrol eder)
    public record ShortenLeaveBody(DateOnly EndDate, string? Reason);
}