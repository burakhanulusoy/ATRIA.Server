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
}