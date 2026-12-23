using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Domain.Enums;
using System.Text.Json.Nodes;

namespace ATRIA.API.Endpoints.Dev;

// SADECE GELİŞTİRME: /api/dev/ai. Özellikler gelene kadar (asistan, özet) AiClient'ı denemek için. Canlıda tanımlanmaz.
public static class DevAiEndpoints
{
    public static void MapDevAiEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/dev/ai/run   gövde: { "failure": null }   ya da   { "failure": "Unavailable" }
        // NE YAPAR: Özet işini bir özelliğin yapacağı gibi AiClient üzerinden bir kez çalıştırır.
        //           failure doluysa (sadece test modunda) ana model bu istek için bozulur: yedek model ve e-posta denenir.
        // KİM: Uygulama sahibi.
        app.MapPost("/api/dev/ai/run", async (
            DevAiRunRequest request,
            AiClient aiClient,
            AiConfiguration configuration,
            AiStatusMonitor status,
            IServiceProvider services,
            CancellationToken cancellationToken) =>
        {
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

                AiAnswer<DevAiText> answer = await aiClient.GenerateAsync<DevAiText>(AiJob.Summary, null,
                    new AiGenerationRequest("Tek kısa Türkçe cümle yaz.", "Merhaba de.", "dev_run", schema), cancellationToken);

                bool usedFallback = status.GetSnapshot().Jobs.Any(j => j.Job == AiJob.Summary && j.FallbackSince is not null);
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
    }
}

public record DevAiRunRequest(AiFailureKind? Failure);

public record DevAiText(string Text);

public record DevAiRunResult(string? Text, AiFailureKind? Failure, bool UsedFallback);