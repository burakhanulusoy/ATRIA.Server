using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Options;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Services;

// Her masraftan sonra sınırlara bakar ve uygulama sahibine e-posta gönderir: %80, %100, birden artan harcama, toplam sınır.
// Şirketi durdurmak buranın işi değil: sınır dolunca CompanyAiAccess kendiliğinden "LimitReached" der.
public class AiLimitAlerter(
    CompanyAiAccess access,
    IAiUsageStore usageStore,
    IRepository<AiLimitAlert> alertRepository,
    IUnitOfWork unitOfWork,
    IEmailQueue emailQueue,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<AiLimitAlerter> logger)
{
    private const int SpikeMultiplier = 3;
    private const decimal SpikeMinimumUsd = 1;     // Birkaç sentlik artış için e-posta gitmesin
    private const int SpikeCompareDays = 14;
    private const int SpikeMinimumDays = 3;        // Yeni şirketin "normali" henüz belli değil

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task CheckAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        CompanyAiState? state = await access.GetAsync(companyId, cancellationToken);
        if (state is null)
        {
            return;
        }

        await CheckMonthlyLimitAsync(state);
        await CheckSpikeAsync(state, cancellationToken);
        await CheckTotalLimitAsync(cancellationToken);
    }

    private async Task CheckMonthlyLimitAsync(CompanyAiState state)
    {
        string name = state.Company.Name;

        if (state.PercentUsed >= 100)
        {
            await SendOnceAsync(state.Company.Id, AiLimitAlertKind.LimitReached, AiMonth.Current(), state.LimitUsd, name, state.SpentUsd,
                title: $"{name} yapay zekâ sınırını doldurdu",
                intro: "Şirketin yapay zekâsı ay sonuna kadar durdu. Süren toplantının özeti yine çıkar.",
                whatNow: "İsterseniz bu ay için ek hak verebilirsiniz. Ek hak verince yapay zekâ hemen açılır.");
        }
        else if (state.PercentUsed >= CompanyAiState.WarningPercent)
        {
            await SendOnceAsync(state.Company.Id, AiLimitAlertKind.EightyPercent, AiMonth.Current(), state.LimitUsd, name, state.SpentUsd,
                title: $"{name} yapay zekâ sınırına yaklaştı (%{state.PercentUsed})",
                intro: "Sınır dolunca şirketin yapay zekâsı ay sonuna kadar durur.",
                whatNow: "Yapmanız gereken bir şey yok. Sınır dolunca bir e-posta daha gelecek.");
        }
    }

    private async Task CheckSpikeAsync(CompanyAiState state, CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime todayStart = AppTimeZone.TurkeyDayStartUtc(today);
        decimal spentToday = await usageStore.GetTotalAsync(state.Company.Id, todayStart, cancellationToken);
        if (spentToday < SpikeMinimumUsd)
        {
            return;
        }

        // Harcama olmayan günler (hafta sonu) ortalamayı düşürmesin diye sayılmaz
        DateTime compareStart = AppTimeZone.TurkeyDayStartUtc(today.AddDays(-SpikeCompareDays));
        (decimal total, int dayCount) = await usageStore.GetSpentDaysAsync(state.Company.Id, compareStart, todayStart, cancellationToken);
        if (dayCount < SpikeMinimumDays || spentToday < total / dayCount * SpikeMultiplier)
        {
            return;
        }

        decimal average = total / dayCount;
        await SendOnceAsync(state.Company.Id, AiLimitAlertKind.SpendingSpike, today, state.LimitUsd, state.Company.Name, state.SpentUsd,
            title: $"{state.Company.Name} bugün normalinin {Math.Floor(spentToday / average)} katını harcadı",
            intro: $"Bugün {AiMoney.Format(spentToday)}, normal günü {AiMoney.Format(average)}. Uzun bir toplantı olabilir.",
            whatNow: "Beklemediğiniz bir şeyse şirketin yapay zekâsını masraflar sayfasından durdurabilirsiniz.");
    }

    private async Task CheckTotalLimitAsync(CancellationToken cancellationToken)
    {
        DateOnly month = AiMonth.Current();
        decimal limit = (await access.GetLimitsAsync()).TotalLimitUsd;
        decimal spent = await usageStore.GetTotalAsync(null, AiMonth.StartUtc(month), cancellationToken);
        if (spent < limit)
        {
            return;
        }

        await SendOnceAsync(null, AiLimitAlertKind.TotalLimitReached, month, limit, "Bütün şirketler", spent,
            title: "Yapay zekâ toplam sınırı doldu",
            intro: "Bütün şirketlerin bu ayki toplam harcaması belirlediğiniz sınırı geçti. Şirketler durmadı.",
            whatNow: "İsterseniz masraflar sayfasından şirketleri tek tek ya da hepsini birden durdurabilirsiniz.");
    }

    private async Task SendOnceAsync(
        Guid? companyId, AiLimitAlertKind kind, DateOnly period, decimal limitUsd, string companyText, decimal spentUsd,
        string title, string intro, string whatNow)
    {
        if (await alertRepository.AnyAsync(a => a.CompanyId == companyId && a.Kind == kind && a.Period == period && a.LimitUsd == limitUsd))
        {
            return;
        }

        string? toEmail = healthOptions.Value.AlertEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Yapay zekâ sınır uyarısı gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
            return;
        }

        // Önce kayıt: aynı anda iki istek gelirse benzersiz indeks ikincisini durdurur, tek e-posta gider
        alertRepository.Add(new AiLimitAlert { CompanyId = companyId, Kind = kind, Period = period, LimitUsd = limitUsd });
        await unitOfWork.SaveChangesAsync();

        var email = new AiLimitEmail(
            ToEmail: toEmail.Trim(),
            Title: title,
            IntroText: intro,
            CompanyText: companyText,
            SpentText: AiMoney.Format(spentUsd),
            LimitText: AiMoney.Format(limitUsd),
            OccurredAtText: AppTimeZone.ToTurkeyTime(DateTime.UtcNow).ToString("d MMMM yyyy, HH:mm", Turkish),
            WhatNowText: whatNow);

        emailQueue.Enqueue(service => service.SendAiLimitAsync(email, CancellationToken.None));
    }
}