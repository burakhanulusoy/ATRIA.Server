using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/load-test. Canlıda tanımlanmaz.
public static class DevLoadTestEndpoints
{
    public static void MapDevLoadTestEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/dev/load-test   (gövde yok)
        // NE YAPAR: Yük testi verisini üretir: 100 şirket, 5.000 kişi, 3 milyon mesaj. Birkaç dakika sürebilir, ilerleme konsolda.
        //           Sadece "yuk-testi" profilinde çalışır; başka veritabanında 400, veri zaten varsa 409 döner.
        // KİM: Uygulama sahibi.
        app.MapPost("/api/dev/load-test", async (
            ILoadTestDataService loadTestData,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            if (!loadTestData.IsLoadTestDatabase())
            {
                return BaseResult<LoadTestDataResult>.Fail(
                    $"Yük testi verisi sadece '{LoadTestMode.DatabaseName}' veritabanına yazılır. API'yi \"yuk-testi\" profiliyle aç.").ToHttpResult();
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
        })
        .WithTags("Dev")
        .RequireAuthorization(Policies.AppOwner);
    }
}