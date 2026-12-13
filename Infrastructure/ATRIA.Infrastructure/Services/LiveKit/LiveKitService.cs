using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.LiveKit;

// LiveKit'in .NET kütüphanesini (Livekit.Server.Sdk.Dotnet) kullanan tek sınıf.
// Singleton: durum tutmaz; RoomServiceClient ve WebhookReceiver güvenle paylaşılır.
public class LiveKitService : ILiveKitService
{
    private readonly LiveKitOptions options;
    private readonly RoomServiceClient roomClient;
    private readonly WebhookReceiver webhookReceiver;
    private readonly ILogger<LiveKitService> logger;

    public LiveKitService(IOptions<LiveKitOptions> liveKitOptions, ILogger<LiveKitService> logger)
    {
        options = liveKitOptions.Value;
        this.logger = logger;

        // Ayar eksikse uygulama açılırken net hata versin (ilk toplantıda değil)
        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.ApiSecret))
        {
            throw new InvalidOperationException("LiveKit:ApiKey (appsettings.json) ve LiveKit:ApiSecret (Secrets.json) dolu olmalı.");
        }

        roomClient = new RoomServiceClient(options.ServerUrl, options.ApiKey, options.ApiSecret);
        webhookReceiver = new WebhookReceiver(options.ApiKey, options.ApiSecret);
    }

    public async Task EnsureRoomAsync(string roomName, int maxParticipants, CancellationToken cancellationToken = default)
    {
        // CreateRoom: oda yoksa açar, varsa mevcut odayı döndürür (iki kez çağırmak güvenli)
        await roomClient.CreateRoom(new CreateRoomRequest
        {
            Name = roomName,
            MaxParticipants = (uint)maxParticipants,
            EmptyTimeout = (uint)options.EmptyTimeoutSeconds,
            DepartureTimeout = (uint)options.DepartureTimeoutSeconds
        });
    }

    public LiveKitJoinInfo CreateJoinInfo(string roomName, Guid userId, string displayName)
    {
        // Sadece BU odaya girebilen bilet. Yayın (kamera, mikrofon, ekran) ve izleme izni var;
        // oda yönetme yetkisi (RoomAdmin) YOK: sessize alma ve çıkarma API'den, yetki kontrolüyle yapılır.
        string token = new AccessToken(options.ApiKey, options.ApiSecret)
            .WithIdentity(userId.ToString())
            .WithName(displayName)
            .WithGrants(new VideoGrants
            {
                RoomJoin = true,
                Room = roomName,
                CanPublish = true,
                CanSubscribe = true,
                CanPublishData = true
            })
            .WithTtl(TimeSpan.FromMinutes(options.TokenLifetimeMinutes))
            .ToJwt();

        return new LiveKitJoinInfo(options.ClientUrl, token);
    }

    public LiveKitWebhookEvent? ParseWebhook(byte[] body, string? authorizationHeader)
    {
        WebhookEvent webhookEvent;
        try
        {
            // İmzayı (bizim anahtarla mı?) ve gövdenin SHA-256 özetini kontrol eder; uymazsa hata fırlatır
            webhookEvent = webhookReceiver.Receive(body, authorizationHeader);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Geçersiz LiveKit webhook isteği reddedildi.");
            return null;
        }

        // Katılımcının kimliği bizim verdiğimiz kullanıcı Id'si (CreateJoinInfo)
        Guid? userId = null;
        if (webhookEvent.Participant is not null && Guid.TryParse(webhookEvent.Participant.Identity, out Guid parsedId))
        {
            userId = parsedId;
        }

        // CreatedAt: Unix zamanı (saniye)
        DateTime occurredAt = webhookEvent.CreatedAt > 0
            ? DateTimeOffset.FromUnixTimeSeconds(webhookEvent.CreatedAt).UtcDateTime
            : DateTime.UtcNow;

        return new LiveKitWebhookEvent(webhookEvent.Id, webhookEvent.Event, webhookEvent.Room?.Name, userId, occurredAt);
    }
}