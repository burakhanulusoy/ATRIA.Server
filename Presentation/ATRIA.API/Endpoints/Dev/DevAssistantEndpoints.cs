using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Assistant.Jobs;
using ATRIA.Domain.Entities;
using Hangfire;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/assistant. Canlıda tanımlanmaz.
public static class DevAssistantEndpoints
{
    public static void MapDevAssistantEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/dev/assistant/morning-summary   gövde: { "companyCode": "ABC-4821" }
        // NE YAPAR: Şirketin sabah özetini mesai saatini beklemeden gönderir; aynı gün tekrar tekrar denenebilir.
        //           Bugün iş günü değilse kimseye gitmez. İş kuyruğa girer, mesajlar birkaç saniye içinde düşer.
        // KİM: Uygulama sahibi.
        app.MapPost("/api/dev/assistant/morning-summary", async (
            DevMorningSummaryRequest request,
            IRepository<Company> companyRepository,
            IBackgroundJobClient jobs) =>
        {
            Company? company = await companyRepository.GetFirstAsync(c => c.Code == request.CompanyCode);
            if (company is null)
            {
                return BaseResult<bool>.NotFound("Şirket bulunamadı.").ToHttpResult();
            }

            // Kuyrukta çalışmalı: bu istekte uygulama sahibinin token'ı var, şirket kapsamı açılamaz
            jobs.Enqueue<MorningSummaryJob>(job => job.SendNowAsync(company.Id, CancellationToken.None));

            return BaseResult<bool>.Success(true).ToHttpResult();
        })
        .WithTags("Dev")
        .RequireAuthorization(Policies.AppOwner);
    }
}

public record DevMorningSummaryRequest(string CompanyCode);