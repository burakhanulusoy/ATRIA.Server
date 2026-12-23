using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Ai.Services;

// Yapay zekâ masrafını yazan TEK yer. Kendi kapsamında hemen kaydeder: çağıranın işlemi geri alınsa da para harcanmıştır,
// aynı anda birden çok istek de aynı DbContext'e takılmaz.
public class AiUsageWriter(IServiceScopeFactory scopeFactory, IAiProvider provider, ILogger<AiUsageWriter> logger)
{
    // Tutarı döner (dolar). Test modunda satır yazılır, tutar 0'dır.
    public async Task<decimal> WriteAsync(AiJob job, Guid? companyId, AiKey key, AiPricedModel model, bool isFallback, AiUsage usage)
    {
        decimal cost = provider.IsTestMode ? 0 : AiCost.Calculate(job, model.Price, usage);

        var record = new AiUsageRecord
        {
            CreatedAt = DateTime.UtcNow,
            CompanyId = companyId,
            Job = job,
            Model = model.Name,
            IsFallback = isFallback,
            ApiKeyId = key.Id,
            ApiKeyName = key.Name,
            AudioSeconds = usage.AudioSeconds,
            InputTokens = usage.InputTokens,
            OutputTokens = usage.OutputTokens,
            InputPrice = model.Price.Input,
            OutputPrice = model.Price.Output,
            CostUsd = cost
        };

        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IAiUsageStore>().AddAndSaveAsync(record);
        }
        catch (Exception exception)
        {
            // Cevap geldi, kullanıcı masraf yazılamadı diye hata görmez; satır log'dan elle eklenebilir
            logger.LogError(exception,
                "Yapay zekâ masrafı kaydedilemedi: {Job}, {Model}, şirket {CompanyId}, {CostUsd} dolar", job, model.Name, companyId, cost);
        }

        if (companyId is Guid id && cost > 0)
        {
            await CheckLimitsAsync(id);
        }

        return cost;
    }

    // %80, %100, birden artan harcama ve toplam sınır e-postaları
    private async Task CheckLimitsAsync(Guid companyId)
    {
        try
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AiLimitAlerter>().CheckAsync(companyId);
        }
        catch (Exception exception)
        {
            // Uyarı gönderilemedi diye kullanıcının işi bozulmaz; sınır yine de geçerlidir
            logger.LogError(exception, "Yapay zekâ sınır kontrolü yapılamadı: şirket {CompanyId}", companyId);
        }
    }
}