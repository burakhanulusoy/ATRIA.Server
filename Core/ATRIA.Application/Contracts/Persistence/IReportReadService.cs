using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence;

// Raporların ham veri sorguları (aktiflik, toplantı, görüşme, izin, tatil). Şirket ELLE verilir:
// gece işinde token yok, şirket filtresi kapatılır (soft delete filtresi çalışır).
// userIds boşsa (null) şirketteki herkes.
public interface IReportReadService
{
    // [fromUtc, toUtc) aralığındaki aktiflik kayıtları + her kişinin fromUtc'den ÖNCEKİ son kaydı
    // (aralık başladığında kişinin durumu: örneğin 08:50'de bağlandıysa 09:00'da aktiftir).
    Task<IReadOnlyList<ActivityEventRow>> GetActivityEventsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Aralıkla kesişen toplantı katılımları: ilk katılıştan son ayrılışa (hâlâ bağlıysa toplantı bitişine ya da şimdiye)
    Task<IReadOnlyList<PresenceInterval>> GetMeetingIntervalsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Aralıkla kesişen açılmış görüşmeler, iki taraf için ayrı satır: açılıştan bitişe (sürüyorsa şimdiye)
    Task<IReadOnlyList<PresenceInterval>> GetCallIntervalsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, CancellationToken cancellationToken = default);

    // O gün onaylı izinde olanlar (yarım gün izinde hangi yarı)
    Task<IReadOnlyList<UserLeaveDay>> GetApprovedLeavesAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateOnly date, CancellationToken cancellationToken = default);

    // O günün şirket tatili (yoksa null)
    Task<HolidayDay?> GetHolidayAsync(Guid companyId, DateOnly date, CancellationToken cancellationToken = default);

    // Şirketin ilk aktiflik kaydının anı (gece işinin ilk çalışmasında nereden başlayacağı). Kayıt yoksa null.
    Task<DateTime?> GetFirstActivityAtAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public record ActivityEventRow(Guid UserId, ActivityState State, DateTime OccurredAt);

public record PresenceInterval(Guid UserId, DateTime StartAt, DateTime EndAt);

public record UserLeaveDay(Guid UserId, HalfDayPart? HalfDay);   // HalfDay boşsa tam gün

public record HolidayDay(string Name, bool IsHalfDay);