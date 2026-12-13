using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Leaves.Jobs;

// Hangfire yıllık işi: her yıl 1 Aralık 03:00'te (Türkiye) çalışır (kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs).
// "Resmî tatilleri otomatik ekle" ayarı açık şirketlere ERTESİ yılın sabit tatillerini ekler.
//
// İK'nın "Türkiye'nin sabit resmî tatillerini ekle" düğmesiyle AYNI komutu çalıştırır (AddTurkeyHolidaysCommand):
// o yıl zaten kayıtlı tarihler atlanır. Bu yüzden iş iki kez çalışsa da (tekrar deneme) çift kayıt oluşmaz.
public class PublicHolidayJob(
    IRepository<Company> companyRepository,
    IServiceScopeFactory scopeFactory,
    ILogger<PublicHolidayJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        int nextYear = LeaveRules.TodayInTurkey().Year + 1;

        List<Company> companies = await companyRepository.GetWhereAsync(c =>
            c.AutoAddPublicHolidays && c.Status != CompanyStatus.Suspended);

        int failedCount = 0;

        foreach (Company company in companies)
        {
            // Bir şirketteki hata diğer şirketleri durdurmasın
            try
            {
                await scopeFactory.RunForCompanyAsync(company.Id, async services =>
                {
                    IMediator mediator = services.GetRequiredService<IMediator>();
                    BaseResult<AddedHolidaysResult> result = await mediator.Send(new AddTurkeyHolidaysCommand(nextYear), cancellationToken);

                    logger.LogInformation("{Year} sabit tatilleri: {CompanyName}, {Added} eklendi, {Skipped} zaten vardı",
                        nextYear, company.Name, result.Data?.AddedCount, result.Data?.SkippedCount);
                });
            }
            catch (Exception exception)
            {
                failedCount++;
                logger.LogError(exception, "{Year} sabit tatilleri eklenemedi. Şirket: {CompanyId}", nextYear, company.Id);
            }
        }

        // Hata olduysa işi başarısız say: Hangfire tekrar dener (eklenmiş tatiller atlandığı için güvenli)
        if (failedCount > 0)
        {
            throw new InvalidOperationException($"{failedCount} şirkette sabit tatiller eklenemedi. Ayrıntı logda.");
        }
    }
}