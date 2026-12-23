using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Options;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Services;

// Yapay zekâ sorunlarını uygulama sahibine e-postayla bildirir: yedek model devrede, bakiye bitti, model ya da OpenAI çalışmıyor.
// Aynı sorun için 6 saatte en fazla bir e-posta. Adres Sistem durumundakiyle aynı (SystemHealth:AlertEmail).
public class AiOwnerNotifier(
    IEmailQueue emailQueue,
    AiStatusMonitor status,
    IOptions<SystemHealthOptions> healthOptions,
    ILogger<AiOwnerNotifier> logger)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public void NotifyFallback(AiJob job, string mainModel, string fallbackModel)
    {
        Send($"fallback:{job}", job, mainModel,
            title: "Yedek model devreye girdi",
            intro: $"{mainModel} cevap vermedi. {AiTexts.JobName(job)} işi {fallbackModel} ile devam ediyor.",
            whatNow: "Yapmanız gereken bir şey yok. Atria ana modeli 5 dakikada bir yeniden dener, düzelince kendiliğinden döner.");
    }

    public void NotifyFailure(AiJob job, string model, AiFailureKind kind)
    {
        // Bakiye ve bağlantı bütün işleri etkiler: iş başına ayrı e-posta gitmez
        string key = AiStatusMonitor.IsConnectionProblem(kind) ? $"connection:{kind}" : $"job:{job}";

        Send(key, job, model,
            title: kind == AiFailureKind.NoBalance ? "OpenAI hesabında bakiye yok" : "Yapay zekâ çalışmıyor",
            intro: AiTexts.ForFailure(kind, model),
            whatNow: "Atria'nın geri kalanı çalışıyor. Sorun çözülünce yapay zekâ kendiliğinden devam eder.");
    }

    private void Send(string key, AiJob job, string model, string title, string intro, string whatNow)
    {
        try
        {
            DateTime now = DateTime.UtcNow;
            string? toEmail = healthOptions.Value.AlertEmail;
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                logger.LogWarning("Yapay zekâ uyarısı gönderilmedi: Secrets.json'da 'SystemHealth:AlertEmail' yok.");
                return;
            }

            if (!status.TryTakeEmail(key, now))
            {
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
            logger.LogError(exception, "Yapay zekâ uyarısı kuyruğa bırakılamadı: {AlertKey}", key);
        }
    }
}