using ATRIA.Application.Contracts.Persistence.Models;

namespace ATRIA.Application.Contracts.Persistence;

// Toplantıların OKUMA sorguları (kişi bilgisiyle birleştirme, sayım, görünürlük filtresi).
// Neden repository değil? Projeksiyon ve alt sorgular EF Core işi; Application EF'i tanımaz (ILeaveReadService ile aynı sebep).
public interface IMeetingReadService
{
    // Toplantının şirketi. Şirket filtresi KAPALI: LiveKit webhook'u token'sız gelir, şirketi buradan öğreniriz.
    // Sadece imzası doğrulanmış webhook işlenirken kullanılır.
    Task<Guid?> GetMeetingCompanyIdAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Kişinin GÖREBİLDİĞİ süren toplantılar, en yeni üstte. Kural MeetingPolicy.CanSee ile aynı:
    //   şirket geneli herkese; departman toplantısı o departmana ve müdüre; davetli/içerideki/istek gönderen her zaman;
    //   gizli toplantı sadece davetli ve içeridekilere.
    Task<IReadOnlyList<LiveMeetingRow>> GetVisibleLiveMeetingsAsync(
        Guid userId, Guid? departmentId, bool isManager, CancellationToken cancellationToken = default);

    // Toplantının bütün katılımcı satırları (içeridekiler, davetliler, bekleyenler, reddedilenler), ada göre
    Task<IReadOnlyList<MeetingParticipantRow>> GetParticipantsAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Toplantı içi sohbet, eskiden yeniye
    Task<IReadOnlyList<MeetingMessageRow>> GetMessagesAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Şu an süren bir toplantının odasına BAĞLI olanlar ("Toplantıda" durumu). userIds null ise şirketin tamamı.
    // Şirket ELLE verilir (ILeaveReadService.GetUsersOnLeaveAsync gibi): arka plan işlerinden de çağrılır.
    Task<IReadOnlySet<Guid>> GetUsersInMeetingAsync(Guid companyId, IReadOnlyCollection<Guid>? userIds, CancellationToken cancellationToken = default);


    // BÜTÜN şirketlerin süren toplantıları (şirket filtresi KAPALI). Sadece temizlik işi kullanır; her toplantıyı
    // kendi şirketinin kapsamında ayrıca açar.
    Task<IReadOnlyList<LiveMeetingRef>> GetAllLiveMeetingsAsync(CancellationToken cancellationToken = default);


    // Toplantının görev listesi: açık görevler (bekleyen, kabul edilen, reddedilen), verilme sırasıyla.
    // Kaldırılan ve iptal olanlar listede yok (tutanakta görünecek).
    Task<IReadOnlyList<MeetingTaskRow>> GetMeetingTasksAsync(Guid meetingId, CancellationToken cancellationToken = default);


    // ---------- GEÇMİŞ VE TUTANAK (sadece biten toplantılar) ----------
    // Görünürlük scope'ta (MeetingHistoryPolicy ile aynı kural), en yeni üstte.

    // Geçmiş listesi, sayfa sayfa
    Task<(IReadOnlyList<MeetingHistoryRow> Rows, int TotalCount)> GetHistoryPageAsync(
        MeetingHistoryScope scope, MeetingHistoryFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    // Aynı liste sayfasız (Excel "Toplantılar" sayfası)
    Task<IReadOnlyList<MeetingHistoryRow>> GetHistoryAsync(
        MeetingHistoryScope scope, MeetingHistoryFilter filter, CancellationToken cancellationToken = default);

    // Bu toplantılarda kişilere düşen görevler (Excel "Görevler" sayfası)
    Task<IReadOnlyList<MeetingTaskExportRow>> GetHistoryTasksAsync(
        MeetingHistoryScope scope, MeetingHistoryFilter filter, CancellationToken cancellationToken = default);

    // Tutanak: katılımcı satırları (ilk giriş sırasıyla, hiç girmeyenler sonda)
    Task<IReadOnlyList<MeetingMinutesParticipantRow>> GetMinutesParticipantsAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Tutanak: toplantının bütün görevleri (kaldırılan ve iptal olanlar dahil), verilme sırasıyla
    Task<IReadOnlyList<MeetingMinutesTaskRow>> GetMinutesTasksAsync(Guid meetingId, CancellationToken cancellationToken = default);

    // Tutanak: görevlerin geçmişi, eskiden yeniye
    Task<IReadOnlyList<WorkTaskHistoryRow>> GetTaskHistoriesAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default);

    // ---------- TOPLANTI HAFIZASI ----------

    // Kişinin özetini GÖREBİLDİĞİ toplantılar (MeetingHistoryPolicy.CanSeeSummary ile aynı kural), bu modelle hazırlanmış olanlar.
    // Gizli toplantı müdüre de gelmez.
    Task<IReadOnlyList<MeetingMemoryRow>> GetVisibleMemoriesAsync(
        MeetingHistoryScope scope, string model, CancellationToken cancellationToken = default);

    // Aynı görünürlük kuralıyla, bu aralıkta BAŞLAMIŞ ve özeti hazır toplantılar, en yeni önce (toUtc dahil değil)
    Task<IReadOnlyList<Guid>> GetVisibleSummaryIdsAsync(
        MeetingHistoryScope scope, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);

    // Kişinin KATILDIĞI, özeti hazır son toplantı; yoksa null. Gizli toplantı sayılmaz.
    Task<Guid?> FindLastAttendedSummaryIdAsync(Guid userId, CancellationToken cancellationToken = default);

    // Aranabilir olmayan, bu modelle hazırlanmamış ya da sonradan düzeltilmiş özetler, en yeni önce.
    // BÜTÜN şirketler (şirket filtresi KAPALI): sadece saatlik iş kullanır, her birini kendi şirketinin kapsamında açar.
    Task<IReadOnlyList<MeetingToRemember>> GetMeetingsToRememberAsync(string model, CancellationToken cancellationToken = default);


}