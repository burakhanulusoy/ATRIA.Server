using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Infrastructure;

// LiveKit (görüntü ve ses sunucusu) ile konuşan TEK yer. Application LiveKit'in kütüphanesini tanımaz;
// sadece bu arayüzü ve aşağıdaki basit kayıtları bilir (yarın başka bir sunucuya geçilse handler'lar değişmez).
public interface ILiveKitService
{

    // LiveKit ayakta ve anahtarımız geçerli mi (Sistem durumu)? Değilse hata fırlatır.
    Task PingAsync(CancellationToken cancellationToken = default);
    // Odayı LiveKit'te açar; aynı adla açıksa dokunmaz. Kapasite ve "boş kalınca kapanma" süreleri oda başına verilir.
    Task EnsureRoomAsync(string roomName, int maxParticipants, CancellationToken cancellationToken = default);

    // Odaya giriş bileti: tarayıcı bu adres ve token'la LiveKit'e bağlanır.
    // Kimlik (identity) = kullanıcı Id'si: webhook'lar kişiyi bununla bildirir.
    LiveKitJoinInfo CreateJoinInfo(string roomName, Guid userId, string displayName);

    // LiveKit'ten gelen webhook'u doğrular (imza + gövdenin özeti) ve çözer. Geçersizse null: sahte istek kabul edilmez.
    LiveKitWebhookEvent? ParseWebhook(byte[] body, string? authorizationHeader);

    // ---------- Oda yönetimi (yetki kontrolü handler'da yapılır; buradaki komutlar LiveKit'e sunucudan gider) ----------

    // Kişinin bir yayınını sessize alır (mikrofon, kamera ya da ekran paylaşımı).
    // Uzaktan AÇMA yok: kişi kendisi açar (gizlilik). Böyle bir yayın yoksa ya da zaten kapalıysa false.
    Task<bool> MuteTrackAsync(string roomName, Guid userId, MeetingTrackKind kind, CancellationToken cancellationToken = default);

    // Odadaki herkesin mikrofonunu kapatır (exceptUserId hariç: kapatan yönetici). Kaç mikrofon kapatıldı?
    Task<int> MuteAllMicrophonesAsync(string roomName, Guid exceptUserId, CancellationToken cancellationToken = default);

    // Kişiyi odadan atar (bağlı değilse bir şey yapmaz)
    Task RemoveParticipantAsync(string roomName, Guid userId, CancellationToken cancellationToken = default);

    // Odayı kapatır: içerideki herkesin bağlantısı kesilir (oda yoksa bir şey yapmaz)
    Task DeleteRoomAsync(string roomName, CancellationToken cancellationToken = default);

    // El kaldırma: kişinin LiveKit'teki özelliği (attribute). Odadaki herkes ve sonradan girenler görür.
    Task SetHandRaisedAsync(string roomName, Guid userId, bool raised, CancellationToken cancellationToken = default);


    // LiveKit'te şu an açık odalar ve her odada bağlı kişiler (oda adı -> kullanıcı Id'leri).
    // Temizlik işi veritabanıyla karşılaştırır. LiveKit'e ulaşılamazsa hata fırlatır: "oda yok" sanılıp toplantı kapatılmasın.
    Task<IReadOnlyDictionary<string, IReadOnlySet<Guid>>> GetActiveRoomsAsync(CancellationToken cancellationToken = default);


    // Kişi şu an odaya bağlı mı? (Aynı kişinin yeni bağlantısı varken eski bağlantının "ayrıldı" olayını ayırt etmek için.)
    // Oda ya da kişi yoksa false.
    Task<bool> IsInRoomAsync(string roomName, Guid userId, CancellationToken cancellationToken = default);

}

// Tarayıcıya verilen bağlantı bilgisi
public record LiveKitJoinInfo(string ServerUrl, string Token);

// Webhook'tan bizim ihtiyacımız olan kısım.
// EventType örnekleri: "room_started", "room_finished", "participant_joined", "participant_left".
// UserId: olay bir katılımcıyla ilgiliyse ve kimlik bizim verdiğimiz Guid ise dolu.

// ParticipantSid: o bağlantının LiveKit'teki numarası (aynı kişinin eski ve yeni bağlantısını ayırmak için).
public record LiveKitWebhookEvent(string EventId, string EventType, string? RoomName, Guid? UserId, DateTime OccurredAt, string? ParticipantSid);