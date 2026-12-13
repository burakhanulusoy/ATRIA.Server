using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Application.Options;
using Microsoft.Extensions.Options;

namespace ATRIA.API.BackgroundServices;

// API çalıştığı sürece arka planda dönen görev: her 30 saniyede hareketsiz kişileri "Uzakta" yapar.
// BackgroundService: .NET'in "uygulamayla birlikte başlayan, uygulamayla birlikte duran" görev sınıfı.
// Singleton olarak çalışır; bu yüzden sadece singleton servisler alır (presence store ve scope factory singleton).
// Durumu PresenceService hesaplar. O scoped (veritabanına bakar), bu yüzden her tur için bir kapsam açılır.
public class AwayDetectionService(
    IPresenceStore presenceStore,
    IServiceScopeFactory scopeFactory,
    IOptions<PresenceOptions> presenceOptions,
    ILogger<AwayDetectionService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // PeriodicTimer: belirli aralıklarla "tık" üretir. Uygulama kapanırken stoppingToken iptal olur, döngü biter.
        using var timer = new PeriodicTimer(CheckInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                TimeSpan awayAfter = TimeSpan.FromMinutes(presenceOptions.Value.AwayAfterMinutes);
                IReadOnlyList<IdleUser> idleUsers = await presenceStore.MarkIdleUsersAsAwayAsync(awayAfter);

                if (idleUsers.Count == 0)
                {
                    continue;
                }

                // Şirket şirket yayınla. Çoğu kişi "Uzakta" görünür; bugün izinli olan "İzinli" kalır
                // (eskiden doğrudan Away yayınlanıyordu; izinli kişi yanlışlıkla Uzakta görünürdü).
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                PresenceService presenceService = scope.ServiceProvider.GetRequiredService<PresenceService>();

                foreach (IGrouping<Guid, IdleUser> company in idleUsers.GroupBy(u => u.CompanyId))
                {
                    List<Guid> userIds = company.Select(u => u.UserId).ToList();
                    await presenceService.BroadcastAsync(company.Key, userIds, stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Bir turdaki hata görevi öldürmesin: kayda yaz, sonraki turda devam et
                logger.LogError(exception, "Uzakta kontrolü sırasında hata oluştu.");
            }
        }
    }
}