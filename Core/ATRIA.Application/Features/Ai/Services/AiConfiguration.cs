using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// Kullanılan anahtarı ve modelleri okuyan TEK yer. Önbellek yok: panelde yapılan değişiklik sonraki istekte geçerli olur.
public class AiConfiguration(
    IRepository<AiApiKey> keyRepository,
    IRepository<AiModelSetting> modelRepository,
    IMessageEncryptor encryptor,
    IAiProvider provider)
{
    // Test modunda anahtar gerekmez. Anahtar yoksa null.
    public async Task<AiKey?> GetKeyAsync()
    {
        if (provider.IsTestMode)
        {
            return new AiKey(null, AiTexts.TestModeKeyName, "test");
        }

        AiApiKey? key = await keyRepository.GetFirstAsync(k => k.RetiredAt == null);
        return key?.EncryptedValue is null ? null : new AiKey(key.Id, key.Name, encryptor.Decrypt(key.EncryptedValue, key.Id));
    }

    public async Task<IReadOnlyList<AiJobModels>> GetModelsAsync()
    {
        List<AiModelSetting> settings = await ReadSettingsAsync();
        return AiModelDefaults.Jobs.Select(job => BuildJob(job, settings)).ToList();
    }

    public async Task<AiJobModels> GetModelsAsync(AiJob job)
    {
        return BuildJob(job, await ReadSettingsAsync());
    }

    // Toplantı hafızasının hangi modelle hazırlandığını gösteren ad. Test modunun sayıları gerçek modelle karışmaz:
    // moda geçince saatlik iş bütün özetleri yeniden hazırlar.
    public async Task<string> GetSearchIndexNameAsync()
    {
        string model = (await GetModelsAsync(AiJob.Search)).Main.Name;
        return provider.IsTestMode ? $"test:{model}" : model;
    }

    // Yedek olarak seçilebilecek modeller: bu işe uygun ve fiyatı bilinen
    public async Task<IReadOnlyList<AiPricedModel>> GetKnownModelsAsync(AiJob job)
    {
        return KnownModels(job, await ReadSettingsAsync());
    }

    // "Önceki modele dön": bir önceki FARKLI modelin ayarı; hiç değiştirilmediyse null
    public async Task<AiModelSetting?> GetPreviousAsync(AiJob job)
    {
        return FindPrevious(job, await ReadSettingsAsync());
    }

    private async Task<List<AiModelSetting>> ReadSettingsAsync()
    {
        List<AiModelSetting> settings = await modelRepository.GetAllAsync();
        return settings.OrderBy(s => s.CreatedAt).ToList();
    }

    private static AiJobModels BuildJob(AiJob job, List<AiModelSetting> settings)
    {
        AiModelSetting? current = settings.LastOrDefault(s => s.Job == job && s.EndedAt == null);
        if (current is null)
        {
            return new AiJobModels(job, AiModelDefaults.MainFor(job), AiModelDefaults.FallbackFor(job), null, null);
        }

        // Yedeğin fiyatı kendi son fiyatıdır: başka bir işte güncellendiyse burada da geçerli olur
        AiPricedModel? fallback = current.FallbackModel is null
            ? null
            : KnownModels(job, settings).FirstOrDefault(m => m.Name == current.FallbackModel);

        return new AiJobModels(
            job,
            new AiPricedModel(current.Model, new AiPrice(current.InputPrice, current.OutputPrice)),
            fallback,
            current.CreatedAt,
            FindPrevious(job, settings)?.Model);
    }

    private static List<AiPricedModel> KnownModels(AiJob job, List<AiModelSetting> settings)
    {
        var known = new Dictionary<string, AiPricedModel>();

        foreach (AiJob other in AiModelDefaults.Jobs.Where(j => AiModelDefaults.AreInterchangeable(job, j)))
        {
            AiPricedModel model = AiModelDefaults.MainFor(other);
            known[model.Name] = model;
        }

        // Eskiden yeniye: en son yazılan fiyat kalır
        foreach (AiModelSetting setting in settings.Where(s => AiModelDefaults.AreInterchangeable(job, s.Job)))
        {
            known[setting.Model] = new AiPricedModel(setting.Model, new AiPrice(setting.InputPrice, setting.OutputPrice));
        }

        return known.Values.OrderBy(m => m.Name, StringComparer.Ordinal).ToList();
    }

    private static AiModelSetting? FindPrevious(AiJob job, List<AiModelSetting> settings)
    {
        AiModelSetting? current = settings.LastOrDefault(s => s.Job == job && s.EndedAt == null);
        if (current is null)
        {
            return null;
        }

        AiModelSetting? previous = settings.LastOrDefault(s => s.Job == job && s.EndedAt != null && s.Model != current.Model);
        if (previous is not null)
        {
            return previous;
        }

        AiPricedModel initial = AiModelDefaults.MainFor(job);
        if (initial.Name == current.Model)
        {
            return null;
        }

        return new AiModelSetting
        {
            Job = job,
            Model = initial.Name,
            InputPrice = initial.Price.Input,
            OutputPrice = initial.Price.Output,
            FallbackModel = AiModelDefaults.FallbackFor(job)?.Name
        };
    }
}