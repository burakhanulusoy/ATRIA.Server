using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;

namespace ATRIA.Application.Features.Ai.Helpers;

// Yapay zekâ ayarları sayfasının üstündeki bant. En ciddi sorun önce.
public static class AiStatusBuilder
{
    public static AiStatusResult Build(AiStatusSnapshot snapshot, IReadOnlyList<AiJobModels> models, bool hasKey, bool isTestMode)
    {
        if (!hasKey && !isTestMode)
        {
            return Create(AiConnectionState.NoKey, "Henüz API anahtarı yok",
                "Anahtar ekleyene kadar hiçbir şirkette yapay zekâ açılamaz.", null);
        }

        if (snapshot.ConnectionProblem is AiProblem problem)
        {
            switch (problem.Kind)
            {
                case AiFailureKind.InvalidKey:
                    return Create(AiConnectionState.InvalidKey, "OpenAI anahtarı kabul etmiyor",
                        "Anahtar silinmiş ya da kapatılmış olabilir. Yeni bir anahtar ekleyin.", problem.Since);
                case AiFailureKind.NoBalance:
                    return Create(AiConnectionState.NoBalance, "OpenAI hesabında bakiye yok",
                        "Not alma ve sorular şu an çalışmıyor. OpenAI hesabınıza bakiye yükleyin, Atria kendiliğinden devam eder.", problem.Since);
                default:
                    return Create(AiConnectionState.Unavailable, "OpenAI cevap vermiyor",
                        "Süren toplantıların notları bekliyor, bağlantı gelince özetleri çıkar. Atria'nın geri kalanı çalışıyor.", problem.Since);
            }
        }

        List<AiJobStatus> broken = snapshot.Jobs.Where(j => j.Problem is not null).ToList();
        if (broken.Count > 0)
        {
            string title = broken.Count == 1 ? $"{AiTexts.JobName(broken[0].Job)} çalışmıyor" : $"{broken.Count} yapay zekâ işi çalışmıyor";
            string message = string.Join(" ", broken.Select(j =>
                $"{AiTexts.JobName(j.Job)}: {AiTexts.ForFailure(j.Problem!.Kind, ModelsOf(models, j).Main.Name)}"));

            return Create(AiConnectionState.ModelProblem, title, message, broken.Min(j => j.Problem!.Since));
        }

        List<AiJobStatus> onFallback = snapshot.Jobs.Where(j => j.FallbackSince is not null).ToList();
        if (onFallback.Count > 0)
        {
            string title = onFallback.Count == 1 ? $"{AiTexts.JobName(onFallback[0].Job)} yedek modelle çalışıyor" : "Yedek modeller devrede";
            string message = string.Join(" ", onFallback.Select(j =>
                $"{ModelsOf(models, j).Main.Name} cevap vermedi, {ModelsOf(models, j).Fallback?.Name} devreye girdi."));

            return Create(AiConnectionState.FallbackInUse, title, $"{message} Ana model düzelince kendiliğinden döner.", onFallback.Min(j => j.FallbackSince));
        }

        return snapshot.LastSuccessAt is null
            ? Create(AiConnectionState.NotChecked, "Bağlantı henüz denenmedi", "Uygulama yeni açıldı. Hemen görmek için bağlantıyı deneyin.", null)
            : Create(AiConnectionState.Working, "Yapay zekâ çalışıyor", "OpenAI son isteğe cevap verdi.", null);

        AiStatusResult Create(AiConnectionState state, string title, string message, DateTime? since)
        {
            return new AiStatusResult(state, title, message, since, snapshot.LastSuccessAt, isTestMode);
        }
    }

    private static AiJobModels ModelsOf(IReadOnlyList<AiJobModels> models, AiJobStatus status)
    {
        return models.First(m => m.Job == status.Job);
    }
}