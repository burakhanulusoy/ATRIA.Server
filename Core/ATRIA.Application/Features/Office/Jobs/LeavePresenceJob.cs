using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Office.Jobs;

// Hangfire gece işi: her gece 00:00'da (Türkiye) çalışır (kaydı: Infrastructure/Extensions/RecurringJobRegistration.cs).
// İzni BUGÜN başlayanların ve DÜN bitenlerin durumunu ofise yayınlar.
//
// "İzinli" durumu zaten her sorguda hesaplanıyor (sayfayı açan doğru görür). Bu iş sadece gece yarısı
// ekranı AÇIK olanların ofisini canlı günceller; bu yüzden sadece durumu değişenler yayınlanır.
// Kullandığı sorgular şirketi ELLE alır; şirket kapsamı (IBackgroundCompanyScope) gerekmez.
public class LeavePresenceJob(
    IRepository<Company> companyRepository,
    ILeaveReadService leaveReadService,
    PresenceService presenceService,
    ILogger<LeavePresenceJob> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        DateOnly today = LeaveRules.TodayInTurkey();
        DateOnly yesterday = today.AddDays(-1);

        // Company bir şirkete ait değil (BaseEntity): şirket filtresi yok, bütün şirketler gelir.
        // Askıdaki şirketlerde kimse giriş yapamadığı için yayına gerek yok.
        List<Company> companies = await companyRepository.GetWhereAsync(c => c.Status != CompanyStatus.Suspended);

        foreach (Company company in companies)
        {
            // Bir şirketteki hata diğer şirketleri durdurmasın
            try
            {
                IReadOnlySet<Guid> onLeaveToday = await leaveReadService.GetUsersOnLeaveAsync(company.Id, today, null, cancellationToken);
                IReadOnlySet<Guid> onLeaveYesterday = await leaveReadService.GetUsersOnLeaveAsync(company.Id, yesterday, null, cancellationToken);

                // Durumu değişenler: bugün izinli olup dün olmayanlar + dün izinli olup bugün olmayanlar
                List<Guid> changed = onLeaveToday.Except(onLeaveYesterday)
                    .Concat(onLeaveYesterday.Except(onLeaveToday))
                    .ToList();

                await presenceService.BroadcastAsync(company.Id, changed, cancellationToken);

                logger.LogInformation("Gece durum yayını: {CompanyName}, {Count} kişi", company.Name, changed.Count);
            }
            catch (Exception exception)
            {
                // Tekrar denemeye gerek yok: sabah sayfayı açan herkes doğru durumu zaten görür
                logger.LogError(exception, "Gece durum yayını yapılamadı. Şirket: {CompanyId}", company.Id);
            }
        }
    }
}