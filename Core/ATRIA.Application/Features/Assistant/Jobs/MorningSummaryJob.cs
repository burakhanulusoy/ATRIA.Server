using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Assistant.Jobs;

// Hangfire tekrarlayan işi, 5 dakikada bir. Mesaisi başlayan her şirketin sabah özetlerini günde BİR KEZ gönderir.
// Kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs.
public class MorningSummaryJob(
    IRepository<Company> companyRepository,
    IServiceScopeFactory scopeFactory,
    ILogger<MorningSummaryJob> logger)
{
    // Sunucu mesai başında kapalıysa özet en geç bu kadar sonra gider; daha geç "Günaydın" yazılmaz
    private static readonly TimeSpan SendingWindow = TimeSpan.FromHours(3);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateTime now = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);
        DateOnly today = DateOnly.FromDateTime(now);

        List<Company> companies = await companyRepository.GetWhereAsync(c =>
            c.Status != CompanyStatus.Suspended && (c.MorningSummarySentOn == null || c.MorningSummarySentOn < today));

        foreach (Company company in companies.Where(c => IsSendingTime(c, TimeOnly.FromDateTime(now))))
        {
            // Bir şirketteki hata diğerlerini durdurmasın. İşaretlenmediyse 5 dakika sonra yeniden denenir.
            try
            {
                await SendAsync(company, today, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Sabah özeti gönderilemedi. Şirket: {CompanyId}", company.Id);
            }
        }
    }

    // SADECE GELİŞTİRME (/api/dev/assistant/morning-summary): saati ve "bugün gitti" işaretini beklemeden gönderir
    public async Task SendNowAsync(Guid companyId, CancellationToken cancellationToken)
    {
        Company? company = await companyRepository.GetByIdAsync(companyId);
        if (company is not null)
        {
            await SendAsync(company, AppTimeZone.TodayInTurkey(), cancellationToken, ignoreMark: true);
        }
    }

    private async Task SendAsync(Company company, DateOnly today, CancellationToken cancellationToken, bool ignoreMark = false)
    {
        await scopeFactory.RunForCompanyAsync(company.Id, async services =>
        {
            IReadOnlyList<MorningSummary> summaries = await services.GetRequiredService<MorningSummaryBuilder>()
                .BuildAsync(company, today, cancellationToken);

            // Hepsi hazır olduktan SONRA işaretlenir: hazırlarken hata olursa 5 dakika sonra yeniden denenebilsin.
            // Göndermeden ÖNCE işaretlenir: yarıda kalırsa kimseye ikinci kez gitmesin.
            bool isMarked = await services.GetRequiredService<IMorningSummaryStore>().TryMarkSentAsync(company.Id, today, cancellationToken);
            if (!isMarked && !ignoreMark)
            {
                return;
            }

            AssistantMessenger messenger = services.GetRequiredService<AssistantMessenger>();
            foreach (MorningSummary summary in summaries)
            {
                await messenger.SendAsync(company.Id, summary.UserId, AssistantMessageKind.MorningSummary, summary.Content);
            }

            logger.LogInformation("Sabah özeti: {CompanyName}, {Count} kişi", company.Name, summaries.Count);
        });
    }

    // TimeOnly farkı gece yarısını sarar: 08:55 - 09:00 = 23 saat 55 dakika, yani henüz değil
    private static bool IsSendingTime(Company company, TimeOnly now)
    {
        return now - company.WorkStartTime < SendingWindow;
    }
}