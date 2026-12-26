using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/load-test. Canlıda tanımlanmaz.
// KİM: Uygulama sahibi. Sadece "yuk-testi" profilinde çalışır; başka veritabanında 400 döner.
public static class DevLoadTestEndpoints
{
    private const string WrongDatabaseMessage =
        $"Yük testi verisi sadece '{LoadTestMode.DatabaseName}' veritabanına yazılır. API'yi \"yuk-testi\" profiliyle aç.";

    public static void MapDevLoadTestEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder loadTest = app.MapGroup("/api/dev/load-test")
            .WithTags("Dev")
            .RequireAuthorization(Policies.AppOwner);

        // POST /api/dev/load-test   (gövde yok)
        // NE YAPAR: 1. parça: 100 şirket, 5.000 kişi, 3 milyon mesaj. Birkaç dakika sürebilir, ilerleme konsolda.
        //           Veri zaten varsa 409 döner.
        loadTest.MapPost("", async (
            ILoadTestDataService loadTestData,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            if (!loadTestData.IsLoadTestDatabase())
            {
                return BaseResult<LoadTestDataResult>.Fail(WrongDatabaseMessage).ToHttpResult();
            }

            if (await loadTestData.IsFilledAsync(cancellationToken))
            {
                return BaseResult<LoadTestDataResult>.Conflict("Yük testi verisi zaten var.").ToHttpResult();
            }

            string? password = configuration["DevSeed:Password"];
            if (string.IsNullOrEmpty(password))
            {
                return BaseResult<LoadTestDataResult>.Fail("Secrets.json'da 'DevSeed:Password' bulunamadı.").ToHttpResult();
            }

            LoadTestDataResult result = await loadTestData.GenerateAsync(password, cancellationToken);
            return BaseResult<LoadTestDataResult>.Success(result).ToHttpResult();
        });


        // POST /api/dev/load-test/activity   (gövde yok)
        // NE YAPAR: 2. parça: var olan sahte kişilere izin, toplantı, görev, görüşme, bildirim, işlem kaydı ve rapor özeti ekler.
        //           Cevapta tablo başına satır sayısı. 1. parça yoksa 400, bu parça zaten varsa 409 döner.
        loadTest.MapPost("/activity", async (
            ILoadTestDataService loadTestData,
            CancellationToken cancellationToken) =>
        {
            if (!loadTestData.IsLoadTestDatabase())
            {
                return BaseResult<LoadTestActivityResult>.Fail(WrongDatabaseMessage).ToHttpResult();
            }

            if (!await loadTestData.IsFilledAsync(cancellationToken))
            {
                return BaseResult<LoadTestActivityResult>.Fail("Önce şirketleri ve mesajları üret: POST /api/dev/load-test").ToHttpResult();
            }

            if (await loadTestData.HasActivityAsync(cancellationToken))
            {
                return BaseResult<LoadTestActivityResult>.Conflict("İş verisi zaten var.").ToHttpResult();
            }

            LoadTestActivityResult result = await loadTestData.AddActivityAsync(cancellationToken);
            return BaseResult<LoadTestActivityResult>.Success(result).ToHttpResult();
        });
    }
}