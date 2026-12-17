using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Application.Features.Reports.Jobs;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev. Canlıda bu uçlar hiç tanımlanmaz (EndpointRegistrations ortamı kontrol eder).
// Kararlar: proje notları, "Örnek veri kararları (16 Aralık 2026)".
public static class DevEndpoints
{
    public static void MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder dev = app.MapGroup("/api/dev")
            .WithTags("Dev")
            .RequireAuthorization(Policies.CompanyUser);


        // POST /api/dev/demo-activity
        // NE YAPAR: Örnek veriyi baştan üretir (önce eskisini siler): 10 örnek çalışan ("demo." kullanıcı adları, seed şifresi),
        //           son 30 günün (dünden geriye) aktiflik kayıtları (örnek ve gerçek kişiler), örnek kişilere toplantı,
        //           görüşme, izin ve görev. Ardından gece özet işini çalıştırır; raporlar hemen dolu gelir. Bugüne dokunmaz.
        // KİM: Müdür. Birkaç saniye sürebilir.
        dev.MapPost("/demo-activity", async (
            ICurrentUserService currentUser,
            IDemoDataService demoData,
            ActivitySummaryJob summaryJob,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            if (!currentUser.IsInRole(RoleNames.Manager))
            {
                return BaseResult<DemoDataResult>.Forbidden("Örnek veriyi sadece müdür üretebilir.").ToHttpResult();
            }

            string? password = configuration["DevSeed:Password"];
            if (string.IsNullOrEmpty(password))
            {
                return BaseResult<DemoDataResult>.Fail("Secrets.json'da 'DevSeed:Password' bulunamadı.").ToHttpResult();
            }

            DemoDataResult result = await demoData.GenerateAsync(currentUser.CompanyId!.Value, password, cancellationToken);
            await summaryJob.RunAsync(cancellationToken);

            return BaseResult<DemoDataResult>.Success(result).ToHttpResult();
        });


        // DELETE /api/dev/demo-activity
        // NE YAPAR: Örnek kişileri ve onlara ait her şeyi, gerçek kişilere eklenen örnek aktifliği siler; özetleri yeniden çıkarır.
        // KİM: Müdür.
        dev.MapDelete("/demo-activity", async (
            ICurrentUserService currentUser,
            IDemoDataService demoData,
            ActivitySummaryJob summaryJob,
            CancellationToken cancellationToken) =>
        {
            if (!currentUser.IsInRole(RoleNames.Manager))
            {
                return BaseResult<DemoDataResult>.Forbidden("Örnek veriyi sadece müdür silebilir.").ToHttpResult();
            }

            DemoDataResult result = await demoData.RemoveAsync(currentUser.CompanyId!.Value, cancellationToken);
            await summaryJob.RunAsync(cancellationToken);

            return BaseResult<DemoDataResult>.Success(result).ToHttpResult();
        });





        // GET /api/dev/audit-logs
        // NE YAPAR: Şirketin en yeni 20 işlem kaydını döner (numara, başlık, işlemi yapan, hedef, önce / sonra, IP, cihaz).
        //           İşlem kaydı altyapısını denemek için; asıl liste, kartlar ve Excel uçları 4. adımda.
        // KİM: Müdür. ANGULAR: kullanılmaz.
        dev.MapGet("/audit-logs", async (
            ICurrentUserService currentUser,
            IAuditLogStore auditLogStore,
            CancellationToken cancellationToken) =>
        {
            if (!currentUser.IsInRole(RoleNames.Manager))
            {
                return BaseResult<List<AuditLogItemResult>>.Forbidden("İşlem kaydını sadece müdür görebilir.").ToHttpResult();
            }

            List<AuditLog> logs = await auditLogStore.GetLatestAsync(20, cancellationToken);
            List<AuditLogItemResult> items = logs.Select(AuditLogItemMapper.ToResult).ToList();

            return BaseResult<List<AuditLogItemResult>>.Success(items).ToHttpResult();
        });






    }
}