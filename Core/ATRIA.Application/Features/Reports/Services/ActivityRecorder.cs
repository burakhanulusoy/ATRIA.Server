using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Reports.Services;

// Aktiflik değişimlerini (aktif / uzakta / çıktı) raporlar için yazan TEK yer.
// Çağıranlar: AppHub (bağlandı, ayrıldı, geri döndü), AwayDetectionService (uzaklaştı),
// ActivitySessionService (sunucu açılırken ve kapanırken açık oturumları kapatır).
//
// Hata yutulur ve kayda yazılır: rapor kaydı yazılamadı diye ofis ekranındaki durum yayını bozulmasın.
// Şirket Id'si elle verilir: bu çağrıların çoğunda HTTP isteği yok (şirket filtresi sadece okumayı etkiler).
public class ActivityRecorder(
    IRepository<ActivityEvent> activityRepository,
    IUnitOfWork unitOfWork,
    ILogger<ActivityRecorder> logger)
{
    // Tek kişi, şimdi
    public async Task RecordAsync(Guid companyId, Guid userId, ActivityState state, CancellationToken cancellationToken = default)
    {
        await RecordManyAsync([new ActivityChange(companyId, userId, state, DateTime.UtcNow)], cancellationToken);
    }

    // Birden çok değişim tek kayıtla (uzaklaşanlar, sunucu açılışı/kapanışı)
    public async Task RecordManyAsync(IReadOnlyCollection<ActivityChange> changes, CancellationToken cancellationToken = default)
    {
        if (changes.Count == 0)
        {
            return;
        }

        try
        {
            foreach (ActivityChange change in changes)
            {
                activityRepository.Add(new ActivityEvent
                {
                    CompanyId = change.CompanyId,
                    UserId = change.UserId,
                    State = change.State,
                    OccurredAt = change.OccurredAt
                });
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Aktiflik kaydı yazılamadı ({Count} değişim).", changes.Count);
        }
    }
}

// Bir aktiflik değişimi. OccurredAt UTC. "Uzakta" için son hareketin anıdır (aşağıda AwayDetectionService açıklaması).
public record ActivityChange(Guid CompanyId, Guid UserId, ActivityState State, DateTime OccurredAt);