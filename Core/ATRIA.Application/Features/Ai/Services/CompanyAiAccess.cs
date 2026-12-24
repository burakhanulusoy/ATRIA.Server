using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// "Bu şirkette yapay zekâ çalışır mı?" kuralının TEK yeri. AiClient her istekten önce, ekranlar durumu göstermek için sorar.
// Bu tablolarda şirket filtresi yok: şirket koşulu burada ELLE yazılır.
public class CompanyAiAccess(
    IRepository<Company> companyRepository,
    IRepository<CompanyAiSetting> settingRepository,
    IRepository<AiConsent> consentRepository,
    IRepository<AiExtraAllowance> extraRepository,
    IRepository<AiLimitSettings> limitRepository,
    IAiUsageStore usageStore)
{
    // Şirket bulunamazsa null
    public async Task<CompanyAiState?> GetAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        Company? company = await companyRepository.GetByIdAsync(companyId);
        if (company is null)
        {
            return null;
        }

        DateOnly month = AiMonth.Current();
        AiLimitSettings limits = await GetLimitsAsync();
        CompanyAiSetting? setting = await settingRepository.GetFirstAsync(s => s.CompanyId == companyId);
        List<AiConsent> consents = await consentRepository.GetWhereAsync(c => c.CompanyId == companyId);
        List<AiExtraAllowance> extras = await extraRepository.GetWhereAsync(e => e.CompanyId == companyId && e.Month == month);
        decimal spent = await usageStore.GetTotalAsync(companyId, AiMonth.StartUtc(month), cancellationToken);

        return Build(company, setting, consents, extras, limits, spent, month, checkLimit: true);
    }

    // Masraf sayfası: bütün şirketler, seçilen ayın harcaması ve ek haklarıyla. Durum her zaman BUGÜNKÜ durumdur:
    // geçmiş bir ayda sınırın dolmuş olması şirketi bugün durdurmaz (isCurrentMonth false).
    public async Task<IReadOnlyList<CompanyAiState>> GetAllAsync(
        DateOnly month, bool isCurrentMonth, IReadOnlyDictionary<Guid, decimal> spentByCompany)
    {
        List<Company> companies = await companyRepository.GetAllAsync();
        AiLimitSettings limits = await GetLimitsAsync();
        Dictionary<Guid, CompanyAiSetting> settings = (await settingRepository.GetAllAsync()).ToDictionary(s => s.CompanyId);
        ILookup<Guid, AiConsent> consents = (await consentRepository.GetAllAsync()).ToLookup(c => c.CompanyId);
        ILookup<Guid, AiExtraAllowance> extras = (await extraRepository.GetWhereAsync(e => e.Month == month)).ToLookup(e => e.CompanyId);

        return companies
            .Select(c => Build(
                c, settings.GetValueOrDefault(c.Id), consents[c.Id], extras[c.Id], limits,
                spentByCompany.GetValueOrDefault(c.Id), month, checkLimit: isCurrentMonth))
            .ToList();
    }

    // Hiç değiştirilmediyse varsayılanlar
    public async Task<AiLimitSettings> GetLimitsAsync()
    {
        return await limitRepository.GetFirstAsync(_ => true) ?? new AiLimitSettings();
    }

    private static CompanyAiState Build(
        Company company, CompanyAiSetting? setting, IEnumerable<AiConsent> consents, IEnumerable<AiExtraAllowance> extras,
        AiLimitSettings limits, decimal spent, DateOnly month, bool checkLimit)
    {
        AiConsent? consent = consents.OrderByDescending(c => c.CreatedAt).FirstOrDefault();
        decimal baseLimit = setting?.CustomMonthlyLimitUsd ?? limits.LimitFor(company.Plan);
        decimal extra = extras.Sum(e => e.AmountUsd);
        bool isLimitReached = checkLimit && spent >= baseLimit + extra;

        return new CompanyAiState(
    company, setting, consent, FindStatus(setting, consent, limits, isLimitReached), spent, baseLimit, extra, month.AddMonths(1),
    limits.DailyQuestionLimit);



    }

    private static CompanyAiStatus FindStatus(CompanyAiSetting? setting, AiConsent? consent, AiLimitSettings limits, bool isLimitReached)
    {
        if (setting?.EnabledAt is null)
        {
            return CompanyAiStatus.NotEnabled;
        }

        if (consent is null)
        {
            return CompanyAiStatus.AwaitingManager;
        }

        // Kapatmış müdüre yazı değişse de kendiliğinden yeniden sorulmaz
        if (consent.Decision != AiConsentDecision.Accepted)
        {
            return CompanyAiStatus.ClosedByManager;
        }

        if (consent.NoticeVersion < AiConsentNotice.CurrentVersion)
        {
            return CompanyAiStatus.AwaitingManager;
        }

        if (limits.AllPausedAt is not null)
        {
            return CompanyAiStatus.PausedForAll;
        }

        if (setting.PausedAt is not null)
        {
            return CompanyAiStatus.PausedByOwner;
        }

        return isLimitReached ? CompanyAiStatus.LimitReached : CompanyAiStatus.Active;
    }
}