using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Options;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Services;

// Her masraftan sonra sınırlara bakar, uygulama sahibine e-posta ve bildirim gönderir: %80, %100, birden artan harcama, toplam sınır.
// %80 ve %100'de müdüre de Atria Asistan'dan yazılır (tutar yazılmaz, sadece yüzde).
// Şirketi durdurmak buranın işi değil: sınır dolunca CompanyAiAccess kendiliğinden "LimitReached" der.
public class AiLimitAlerter(
    CompanyAiAccess access,
    AiSpikeCalculator spikeCalculator,
    IAiUsageStore usageStore,
    IRepository<AiLimitAlert> alertRepository,
    IUnitOfWork unitOfWork,
    IEmailQueue emailQueue,
    AssistantMessenger assistant,
    OwnerNotificationSender ownerNotifications,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<AiLimitAlerter> logger)
{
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
            bool isFirst = await SendOnceAsync(state.Company.Id, AiLimitAlertKind.LimitReached, AiMonth.Current(), state.LimitUsd, name, state.SpentUsd,
                OwnerNotificationTexts.AiLimitReached(name),
                title: $"{name} yapay zekâ sınırını doldurdu",
                intro: "Şirketin yapay zekâsı ay sonuna kadar durdu. Süren toplantının özeti yine çıkar.",
                whatNow: "İsterseniz bu ay için ek hak verebilirsiniz. Ek hak verince yapay zekâ hemen açılır.");

            if (isFirst)
            {
                await assistant.SendToManagersAsync(state.Company.Id, AssistantMessageKind.AiLimitReached, AssistantTexts.AiLimitReached(state.RenewsOn));
            }
        }
        else if (state.PercentUsed >= CompanyAiState.WarningPercent)
        {
            bool isFirst = await SendOnceAsync(state.Company.Id, AiLimitAlertKind.EightyPercent, AiMonth.Current(), state.LimitUsd, name, state.SpentUsd,
                OwnerNotificationTexts.AiLimitWarning(name, CompanyAiState.WarningPercent),
                title: $"{name} yapay zekâ sınırına yaklaştı (%{state.PercentUsed})",
                intro: "Sınır dolunca şirketin yapay zekâsı ay sonuna kadar durur.",
                whatNow: "Yapmanız gereken bir şey yok. Sınır dolunca bir e-posta daha gelecek.");

            if (isFirst)
            {
                await assistant.SendToManagersAsync(state.Company.Id, AssistantMessageKind.AiLimitWarning,
                    AssistantTexts.AiLimitWarning(state.PercentUsed, state.RenewsOn));
            }
        }
    }

    private async Task CheckSpikeAsync(CompanyAiState state, CancellationToken cancellationToken)
    {
        AiSpike? spike = await spikeCalculator.FindAsync(state.Company.Id, cancellationToken);
        if (spike is null)
        {
            return;
        }

        decimal times = Math.Floor(spike.TodayUsd / spike.AverageUsd);

        await SendOnceAsync(state.Company.Id, AiLimitAlertKind.SpendingSpike, AppTimeZone.TodayInTurkey(), state.LimitUsd, state.Company.Name, state.SpentUsd,
            OwnerNotificationTexts.AiSpendingSpike(state.Company.Name, times),
            title: $"{state.Company.Name} bugün normalinin {times} katını harcadı",
            intro: $"Bugün {AiMoney.Format(spike.TodayUsd)}, normal günü {AiMoney.Format(spike.AverageUsd)}. Uzun bir toplantı olabilir.",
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
            OwnerNotificationTexts.AiTotalLimitReached(),
            title: "Yapay zekâ toplam sınırı doldu",
            intro: "Bütün şirketlerin bu ayki toplam harcaması belirlediğiniz sınırı geçti. Şirketler durmadı.",
            whatNow: "İsterseniz masraflar sayfasından şirketleri tek tek ya da hepsini birden durdurabilirsiniz.");
    }

    // Bu uyarı bu dönem için daha önce verildiyse false döner
    private async Task<bool> SendOnceAsync(
        Guid? companyId, AiLimitAlertKind kind, DateOnly period, decimal limitUsd, string companyText, decimal spentUsd,
        NotificationContent notification, string title, string intro, string whatNow)
    {
        if (await alertRepository.AnyAsync(a => a.CompanyId == companyId && a.Kind == kind && a.Period == period && a.LimitUsd == limitUsd))
        {
            return false;
        }

        // Önce kayıt: aynı anda iki istek gelirse benzersiz indeks ikincisini durdurur, uyarı tek kez gider
        alertRepository.Add(new AiLimitAlert { CompanyId = companyId, Kind = kind, Period = period, LimitUsd = limitUsd });
        await unitOfWork.SaveChangesAsync();
        await ownerNotifications.SendAsync(NotificationKind.OwnerAiLimit, notification, companyId);

        string? toEmail = healthOptions.Value.AlertEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            logger.LogWarning("Yapay zekâ sınır uyarısının e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
            return true;
        }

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
        return true;
    }
}