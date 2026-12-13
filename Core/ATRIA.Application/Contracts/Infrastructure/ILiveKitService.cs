namespace ATRIA.Application.Contracts.Infrastructure;

// LiveKit (görüntü ve ses sunucusu) ile konuşan TEK yer. Application LiveKit'in kütüphanesini tanımaz;
// sadece bu arayüzü ve aşağıdaki basit kayıtları bilir (yarın başka bir sunucuya geçilse handler'lar değişmez).
public interface ILiveKitService
{
    // Odayı LiveKit'te açar; aynı adla açıksa dokunmaz. Kapasite ve "boş kalınca kapanma" süreleri oda başına verilir.
    Task EnsureRoomAsync(string roomName, int maxParticipants, CancellationToken cancellationToken = default);

    // Odaya giriş bileti: tarayıcı bu adres ve token'la LiveKit'e bağlanır.
    // Kimlik (identity) = kullanıcı Id'si: webhook'lar kişiyi bununla bildirir.
    LiveKitJoinInfo CreateJoinInfo(string roomName, Guid userId, string displayName);

    // LiveKit'ten gelen webhook'u doğrular (imza + gövdenin özeti) ve çözer. Geçersizse null: sahte istek kabul edilmez.
    LiveKitWebhookEvent? ParseWebhook(byte[] body, string? authorizationHeader);
}

// Tarayıcıya verilen bağlantı bilgisi
public record LiveKitJoinInfo(string ServerUrl, string Token);

// Webhook'tan bizim ihtiyacımız olan kısım.
// EventType örnekleri: "room_started", "room_finished", "participant_joined", "participant_left".
// UserId: olay bir katılımcıyla ilgiliyse ve kimlik bizim verdiğimiz Guid ise dolu.
public record LiveKitWebhookEvent(string EventId, string EventType, string? RoomName, Guid? UserId, DateTime OccurredAt);