using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/ai. Özellikler gelene kadar (asistan, özet) AiClient'ı denemek için. Canlıda tanımlanmaz.
public static class DevAiEndpoints
{
    public static void MapDevAiEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/dev/ai/run   gövde: { "failure": null, "companyCode": null }   (failure: "Unavailable", companyCode: "ABC-4821" olabilir)
        // NE YAPAR: Özet işini bir özelliğin yapacağı gibi AiClient üzerinden bir kez çalıştırır.
        //           failure doluysa (sadece test modunda) ana model bu istek için bozulur: yedek model ve e-posta denenir.
        // KİM: Uygulama sahibi.
        app.MapPost("/api/dev/ai/run", async (
            DevAiRunRequest request,
            AiClient aiClient,
            AiConfiguration configuration,
            AiStatusMonitor status,
            IRepository<Company> companyRepository,
            IServiceProvider services,
            CancellationToken cancellationToken) =>
        {
            Company? company = string.IsNullOrWhiteSpace(request.CompanyCode)
                ? null
                : await companyRepository.GetFirstAsync(c => c.Code == request.CompanyCode);
            string mainModel = (await configuration.GetModelsAsync(AiJob.Summary)).Main.Name;
            IAiTestSwitch? testSwitch = services.GetService<IAiTestSwitch>();

            if (request.Failure is AiFailureKind failure)
            {
                if (testSwitch is null)
                {
                    return BaseResult<DevAiRunResult>.Fail("Model sadece test modunda bozulabilir (Ai:Provider Fake).").ToHttpResult();
                }

                testSwitch.Break(mainModel, failure);
            }

            try
            {
                var schema = new JsonObject
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["required"] = new JsonArray("text"),
                    ["properties"] = new JsonObject { ["text"] = new JsonObject { ["type"] = "string" } }
                };

                AiAnswer<DevAiText> answer = await aiClient.GenerateAsync<DevAiText>(AiJob.Summary, company?.Id,
                    new AiGenerationRequest("Tek kısa Türkçe cümle yaz.", "Merhaba de.", "dev_run", schema), cancellationToken: cancellationToken);

                bool usedFallback = (await status.GetSnapshotAsync()).Jobs.Any(j => j.Job == AiJob.Summary && j.FallbackSince is not null);
                return BaseResult<DevAiRunResult>.Success(
                    new DevAiRunResult(answer.Value?.Text, answer.Failure, usedFallback)).ToHttpResult();
            }
            finally
            {
                testSwitch?.Repair(mainModel);
            }
        })
        .WithTags("Dev")
        .RequireAuthorization(Policies.AppOwner);


        // POST /api/dev/ai/spend   gövde: { "companyCode": "ABC-4821", "amountUsd": 4.5 }
        // NE YAPAR: Şirkete deneme harcaması yazar (OpenAI'a istek gitmez) ve sınırlara bakar: test modunda tutar 0 olduğu için
        //           %80 ve %100 başka türlü denenemez. Satırların anahtar adı "Deneme harcaması".
        // KİM: Uygulama sahibi.
        app.MapPost("/api/dev/ai/spend", async (
            DevAiSpendRequest request,
            IRepository<Company> companyRepository,
            IAiUsageStore usageStore,
            AiLimitAlerter alerter,
            CancellationToken cancellationToken) =>
        {
            Company? company = await companyRepository.GetFirstAsync(c => c.Code == request.CompanyCode);
            if (company is null)
            {
                return BaseResult<bool>.NotFound("Şirket bulunamadı.").ToHttpResult();
            }

            await usageStore.AddAndSaveAsync(new AiUsageRecord
            {
                CreatedAt = DateTime.UtcNow.AddDays(-(request.DaysAgo ?? 0)),
                CompanyId = company.Id,
                Job = AiJob.Summary,
                Model = "deneme",
                ApiKeyName = "Deneme harcaması",
                CostUsd = request.AmountUsd
            }, cancellationToken);
            await alerter.CheckAsync(company.Id, cancellationToken);

            return BaseResult<bool>.Success(true).ToHttpResult();
        })
        .WithTags("Dev")
        .RequireAuthorization(Policies.AppOwner);
    }
}

// CompanyCode boşsa masraf şirketsiz yazılır; doluysa şirketin durumu ve hakkı da kontrol edilir
public record DevAiRunRequest(AiFailureKind? Failure, string? CompanyCode);

// DaysAgo: harcama kaç gün önceye yazılsın (geçen ayla karşılaştırmayı denemek için); boşsa bugün
public record DevAiSpendRequest(string CompanyCode, decimal AmountUsd, int? DaysAgo);
public record DevAiText(string Text);

public record DevAiRunResult(string? Text, AiFailureKind? Failure, bool UsedFallback);