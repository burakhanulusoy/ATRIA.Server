using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Options;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Services;

// Yapay zekâ sorunlarını uygulama sahibine e-posta ve bildirimle haber verir: yedek model devrede, bakiye bitti, model ya da
// OpenAI çalışmıyor. Aynı sorun için 6 saatte en fazla bir kez. Adres Sistem durumundakiyle aynı (SystemHealth:AlertEmail).
public class AiOwnerNotifier(
    IEmailQueue emailQueue,
    AiStatusMonitor status,
    IServiceScopeFactory scopeFactory,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<AiOwnerNotifier> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task NotifyFallbackAsync(AiJob job, string mainModel, string fallbackModel)
    {
        await SendAsync($"fallback:{job}", job, mainModel, OwnerNotificationTexts.AiFallback(job, fallbackModel),
            title: "Yedek model devreye girdi",
            intro: $"{mainModel} cevap vermedi. {AiTexts.JobName(job)} işi {fallbackModel} ile devam ediyor.",
            whatNow: "Yapmanız gereken bir şey yok. Atria ana modeli 5 dakikada bir yeniden dener, düzelince kendiliğinden döner.");
    }

    public async Task NotifyFailureAsync(AiJob job, string model, AiFailureKind kind)
    {
        // Bakiye ve bağlantı bütün işleri etkiler: iş başına ayrı e-posta gitmez
        string key = AiStatusMonitor.IsConnectionProblem(kind) ? $"connection:{kind}" : $"job:{job}";

        // Anahtar ve bağlantı sorununun bildirimi Sistem durumundan gelir ("Yapay zekâ çalışmıyor"): iki kez yazılmaz
        NotificationContent? notification = kind is AiFailureKind.InvalidKey or AiFailureKind.Unavailable
            ? null
            : OwnerNotificationTexts.AiFailure(job, model, kind);

        await SendAsync(key, job, model, notification,
            title: kind == AiFailureKind.NoBalance ? "OpenAI hesabında bakiye yok" : "Yapay zekâ çalışmıyor",
            intro: AiTexts.ForFailure(kind, model),
            whatNow: "Atria'nın geri kalanı çalışıyor. Sorun çözülünce yapay zekâ kendiliğinden devam eder.");
    }

    private async Task SendAsync(
        string key, AiJob job, string model, NotificationContent? notification, string title, string intro, string whatNow)
    {
        try
        {
            DateTime now = DateTime.UtcNow;
            if (!status.TryTakeAlert(key, now))
            {
                return;
            }

            if (notification is not null)
            {
                // Kendi kapsamında: yapay zekâyı çağıran işlemin henüz kaydedilmemiş değişiklikleri bildirimle birlikte yazılmasın
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<OwnerNotificationSender>().SendAsync(NotificationKind.OwnerAiProblem, notification);
            }

            string? toEmail = healthOptions.Value.AlertEmail;
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                logger.LogWarning("Yapay zekâ uyarısının e-postası gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
                return;
            }

            var email = new AiAlertEmail(
                ToEmail: toEmail.Trim(),
                Title: title,
                IntroText: intro,
                JobText: AiTexts.JobName(job),
                ModelText: model,
                OccurredAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
                WhatNowText: whatNow);

            emailQueue.Enqueue(service => service.SendAiAlertAsync(email, CancellationToken.None));
        }
        catch (Exception exception)
        {
            // Uyarı gönderilemedi diye çalışan iş bozulmaz
            logger.LogError(exception, "Yapay zekâ uyarısı gönderilemedi: {AlertKey}", key);
        }
    }
}