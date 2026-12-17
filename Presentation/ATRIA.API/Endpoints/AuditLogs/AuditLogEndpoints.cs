using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.AuditLogs.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.AuditLogs;

// İŞLEM KAYDI: /api/audit-logs. Sadece müdür (yetki kontrolü handler'larda; diğer roller 403 ve bu deneme de kayda düşer).
// Kararlar: proje notları, "İşlem kaydı kararları (17 Aralık 2026)" ve "İşlem kaydı 4. adım kararları".
public static class AuditLogEndpoints
{
    public static void MapAuditLogEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder auditLogs = app.MapGroup("/api/audit-logs")
            .WithTags("AuditLogs")
            .RequireAuthorization(Policies.CompanyUser);


        // GET /api/audit-logs?from=2026-11-18&to=2026-12-17&category=Security&severity=Critical&actorUserId=...
        //                    &actorKind=System&targetId=...&ip=203.0.113.47&search=izin&includeLogins=true&page=1
        // NE YAPAR: Şirketin işlem kayıtları, yeniden eskiye, 20'li sayfa. Satırda zaman, olay (başlık, özet, kod),
        //           işlemi yapan (ad ve ikinci satır), hedef ve önem. Ayrıntı, IP ve cihaz /{id}'de.
        // SÜZGEÇ: Tarih boşsa son 30 gün, en fazla 12 ay (Türkiye günleri). Başarılı girişler includeLogins=true değilse gizli.
        //         search: işlemi yapan, hedef, özet, olay kodu ve başlığında; "K-2026-018452" ya da "18452" kayıt numarasında.
        //         actorKind: System ("Atria (otomatik)"), Anonymous ("Oturum açılmadı"), User.
        // KİM: Sadece müdür.
        // ANGULAR: Şirket yönetimi > İşlem kaydı sekmesindeki "Kayıtlar" tablosu, süzgeçler ve sayfalama. Ayrıntı panelindeki
        //          "Bu kişiyle ilgili kayıtlar" targetId, "Bu kullanıcının yaptığı işlemler" actorUserId,
        //          "Bu IP adresinin bütün kayıtları" ip (ayrıntıdaki ipAddressValue) ile bu ucu çağırır.
        auditLogs.MapGet("", async ([AsParameters] GetAuditLogsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/audit-logs/{id}
        // NE YAPAR: Bir kaydın ayrıntısı: kayıt no, zaman, işlemi yapan, hedef, önce / sonra değerleri, ek bilgiler,
        //           IP ve cihaz; Kritik güvenlik olaylarında kural metni (rule).
        // KİM: Sadece müdür. Başka şirketin kaydı 404.
        // ANGULAR: Tablodan bir satıra tıklayınca sağda açılan ayrıntı paneli.
        auditLogs.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAuditLogQuery(id), cancellationToken);
            return response.ToHttpResult();
        });





        // GET /api/audit-logs/summary?from=2026-11-18&to=2026-12-17
        // NE YAPAR: Ekranın üst kısmı. Dört kart (toplam kayıt, kritik olay, başarısız giriş, kilitlenen hesap) ve önceki eşit
        //           dönemin sayıları; günlük işlem grafiği (kategoriye göre, başarılı girişler hariç, isWorkDay ile hafta sonu ve
        //           tatil); kategori dağılımı; dönemde işlem yapan herkes (sayısıyla); uyarı bandı (son 24 saatteki en fazla
        //           3 Kritik olay, dönemden bağımsız; hedef müdürün kendisiyse concernsMe).
        // DÖNEM: Liste ile aynı (boşsa son 30 gün, en fazla 12 ay).
        // KİM: Sadece müdür.
        // ANGULAR: İşlem kaydı sekmesinin kartları, "Günlük işlemler", "Kategoriye göre", "En çok işlem yapanlar" (ilk 5 ve
        //          "Diğer N kişi"), uyarı bandı; "İşlemi yapan" süzgecinin açılır listesi de actors'tan dolar.
        auditLogs.MapGet("/summary", async ([AsParameters] GetAuditLogSummaryQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/audit-logs/security?from=2026-11-18&to=2026-12-17
        // NE YAPAR: Güvenlik bölümü. Yetkisiz işlem ve istek sınırı sayıları, hesap bilgisi değişiklikleri (şifre, e-posta,
        //           telefon), başarısız girişlerin saat dağılımı (24 dilim, Türkiye saati), en çok deneme gelen ilk 5 IP
        //           (cihaz, deneme, hesap sayısı, son deneme, durum) ve "Diğer N adresten M deneme".
        // DÖNEM: Liste ile aynı. KİM: Sadece müdür.
        // ANGULAR: İşlem kaydı sekmesinin Güvenlik bölümü; summary ile paralel istenir. IP satırına tıklayınca liste
        //          ip=ipAddressValue ile açılır; "Güvenlik kayıtlarını listele" category=Security.
        auditLogs.MapGet("/security", async ([AsParameters] GetAuditLogSecurityQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });






        // GET /api/audit-logs/excel?from=...&to=...&category=...&severity=...&actorUserId=...&actorKind=...&targetId=...&ip=...&search=...&includeLogins=...
        // NE YAPAR: Listedeki süzgecin BÜTÜN sonuçlarını kurumsal Excel'e aktarır (tek sayfa "Kayıtlar": no, zaman, olay, 
        //           kategori, önem, işlemi yapan, rol, hedef, özet, değişiklikler, ek bilgiler, IP, cihaz). 2. satırda süzgeç.
        //           En fazla 50.000 kayıt; fazlası 400 ("dönemi daraltın"). İndirme de kayda girer (audit.excel).
        // KİM: Sadece müdür.
        // ANGULAR: İşlem kaydı sekmesinin sağ üstündeki "Excel'e aktar" (ekrandaki süzgeçlerle).
        auditLogs.MapGet("/excel", async ([AsParameters] ExportAuditLogsQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToFileResult();   // Hata varsa JSON hata cevabı, yoksa dosya
        });








    }
}