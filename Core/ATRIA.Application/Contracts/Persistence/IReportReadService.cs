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

    // ---------- Dönem raporu (Raporum; 4. adımda yöneticinin kişi raporu) ----------

    // [from, to] günlerinin özetleri (Türkiye takvimi)
    Task<IReadOnlyList<DailySummaryRow>> GetDailySummariesAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    // [from, to] ile kesişen onaylı izinler
    Task<IReadOnlyList<LeaveRangeRow>> GetApprovedLeavesBetweenAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    // [from, to] arasındaki şirket tatilleri: gün -> tatil
    Task<IReadOnlyDictionary<DateOnly, HolidayDay>> GetHolidaysBetweenAsync(
        Guid companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    // Şirkette raporun dayandığı en eski gün: ilk ham kaydın ya da ilk özetin günü (hangisi eskiyse). Hiç yoksa null.
    // Bundan önceki günler "kayıt yok" (modül açılmadan önce).
    Task<DateOnly?> GetFirstReportDateAsync(Guid companyId, CancellationToken cancellationToken = default);


    // Raporun başlığındaki kişi bilgisi (ad, soyad, unvan, departman) ve yetki kontrolü için hesap durumu.
    // Kişi bu şirkette değilse null.
    Task<ReportPersonRow?> GetReportPersonAsync(Guid companyId, Guid userId, CancellationToken cancellationToken = default);

    // Yöneticinin kişi raporu için kişi arama ("Kişisel raporlar, kişi ara"). Taslaklar hiç gelmez.
    // departmentIds boşsa (null) şirketteki herkes; includeClosed: kapatılmış hesaplar da (sadece müdür).
    Task<IReadOnlyList<ReportPersonOptionRow>> SearchReportPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid>? departmentIds, bool includeClosed, string? search, int limit,
        CancellationToken cancellationToken = default);

    // Kişilerin işe başlama tarihleri (girilmemişse sözlükte yok). Bundan önceki günler "kayıt yok".
    Task<IReadOnlyDictionary<Guid, DateOnly>> GetEmploymentStartDatesAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    // Raporun kapsamındaki kişiler: açık hesaplar (aktif ve ilk girişi bekleyen; taslak hariç).
    // departmentIds boşsa (null) şirketteki herkes (departmanı olmayanlar dahil).
    // includeClosed: kapatılmış hesaplar da (müdürün Excel'i; ekranda hep false).
    Task<IReadOnlyList<ReportScopePerson>> GetReportPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid>? departmentIds, bool includeClosed = false, CancellationToken cancellationToken = default);
    // Şirketin departmanları ve yöneticileri (ada göre)
    Task<IReadOnlyList<ReportDepartmentRow>> GetReportDepartmentsAsync(Guid companyId, CancellationToken cancellationToken = default);

    // [fromUtc, toUtc) ile kesişen toplantılar: süre (sürüyorsa şimdiye kadar), kapasite ve gerçekten katılan kişi sayısı
    Task<IReadOnlyList<MeetingStatsRow>> GetMeetingStatsBetweenAsync(
        Guid companyId, DateTime fromUtc, DateTime toUtc, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Bekleyen izin talepleri: yöneticilerin onayında ve İK onayında (userIds boşsa şirketteki herkes)
    Task<PendingLeaveCounts> GetPendingLeaveCountsAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default);

    // Görevlerim'de görünen görevlerden: bitiş tarihi [from, to] içinde olanlar ve tamamlanma anı [fromUtc, toUtc) içinde olanlar
    Task<IReadOnlyList<ReportTaskRow>> GetTasksForReportAsync(
        Guid companyId, Guid userId, DateOnly from, DateOnly to, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);





    // Şirket raporunun Excel'i, görev sütunları (kişiler için tek sorgu): tamamlanma anı [fromUtc, toUtc) içinde olan
    // tamamlanmış görevler ve bugün itibarıyla geciken görevler (Görevlerim'de görünenler)
    Task<IReadOnlyList<ReportPersonTaskRow>> GetTaskRowsForPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, DateTime fromUtc, DateTime toUtc, DateOnly today,
        CancellationToken cancellationToken = default);



    // ---------- İzin defteri ----------

    // Defteri çıkarılabilecek kişiler: aktif, ilk girişi bekleyen ve kapatılmış hesaplar (taslak hariç), ada göre.
    // userIds ve departmentId boşsa (null) şirketteki herkes.
    Task<IReadOnlyList<LedgerPersonRow>> GetLedgerPeopleAsync(
        Guid companyId, IReadOnlyCollection<Guid>? userIds, Guid? departmentId, CancellationToken cancellationToken = default);

    // Yılın onaylı yıllık izinleri (başlangıcı o yılda; yıllık izin yılı aşamaz) ve son onayın zamanı ile onaylayanı
    Task<IReadOnlyList<LedgerLeaveRow>> GetLedgerLeavesAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, int year, CancellationToken cancellationToken = default);

    // Yılın bakiye düzeltmeleri (açılış bakiyesi, ek izin, hata düzeltmesi)
    Task<IReadOnlyList<LedgerAdjustmentRow>> GetLedgerAdjustmentsAsync(
        Guid companyId, IReadOnlyCollection<Guid> userIds, int year, CancellationToken cancellationToken = default);



}

public record DailySummaryRow(
    Guid UserId,
    DateOnly Date,
    int PlannedWorkSeconds,
    int OnlineSeconds,
    int ActiveSeconds,
    int AwaySeconds,
    int MeetingSeconds,
    int CallSeconds,
    DateTime? FirstOnlineAt,
        DateTime? LastOnlineAt,
    int[] HourlyOnlineMinutes);




public record ReportScopePerson(
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    Guid? DepartmentId,
    string? DepartmentName,
    AccountStatus Status,
    PresenceStatus ChosenStatus)
{
    public string FullName => $"{FirstName} {LastName}";
}

public record ReportDepartmentRow(Guid Id, string Name, Guid? ManagerId, string? ManagerName);

public record MeetingStatsRow(Guid MeetingId, string Title, DateTime StartedAt, DateTime EndAt, int Capacity, int AttendedCount);

public record PendingLeaveCounts(int PendingManager, int PendingHumanResources);

public record LeaveRangeRow(Guid UserId, DateOnly StartDate, DateOnly EndDate, HalfDayPart? HalfDay, LeaveType Type);

public record ReportTaskRow(Guid Id, string Title, DateOnly DueDate, WorkTaskStatus Status, DateTime? CompletedAt);


// İzin defteri. CreatedAt: kişinin Atria'ya eklendiği an (devir zinciri o yıldan başlar).
public record LedgerPersonRow(
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    string? DepartmentName,
    AccountStatus Status,
    DateTime CreatedAt,
    DateOnly? EmploymentStartDate,
    string? NationalId)
{
    public string FullName => $"{FirstName} {LastName}";
}

// ApprovedAt UTC; ApprovedBy son onaylayanın o anki adı (geçmiş değişmez kuralı)
public record LedgerLeaveRow(
    Guid UserId,
    DateOnly StartDate,
    DateOnly EndDate,
    HalfDayPart? HalfDay,
    decimal Days,
    DateTime? ApprovedAt,
    string? ApprovedBy);

public record LedgerAdjustmentRow(Guid UserId, decimal Days, string Reason, string AdjustedByName, DateTime CreatedAt);

// Şirket raporunun Excel'i için görev satırı (kişi başına sayılar bellekte hesaplanır)
public record ReportPersonTaskRow(Guid UserId, DateOnly DueDate, WorkTaskStatus Status, DateTime? CompletedAt);



public record ActivityEventRow(Guid UserId, ActivityState State, DateTime OccurredAt);

// Toplantı ya da görüşme aralığı. SourceId: toplantı ya da görüşme Id'si (sayım için).
// Label: toplantının adı ya da görüşülen kişinin adı (Bugünün akışı etiketleri).
public record PresenceInterval(Guid UserId, DateTime StartAt, DateTime EndAt, Guid SourceId, string Label);

public record UserLeaveDay(Guid UserId, HalfDayPart? HalfDay, LeaveType Type);   // HalfDay boşsa tam gün

public record HolidayDay(string Name, bool IsHalfDay);

public record ReportPersonRow(
    string FirstName,
    string LastName,
    string Title,
    Guid? DepartmentId,
    string? DepartmentName,
    AccountStatus Status);

public record ReportPersonOptionRow(
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    string? DepartmentName,
    AccountStatus Status);