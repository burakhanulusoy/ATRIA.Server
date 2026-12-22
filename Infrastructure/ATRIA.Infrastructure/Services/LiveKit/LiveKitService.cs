using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;
using ATRIA.Infrastructure.Options;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ATRIA.Infrastructure.Services.LiveKit;

// LiveKit'in .NET kütüphanesini (Livekit.Server.Sdk.Dotnet) kullanan tek sınıf.
// Singleton: durum tutmaz; RoomServiceClient ve WebhookReceiver güvenle paylaşılır.
public class LiveKitService : ILiveKitService
{
    // El kaldırma bilgisinin LiveKit'teki adı. Angular da bu adı okur (participant.attributes["hand"]).
    private const string HandAttribute = "hand";

    private readonly LiveKitOptions options;
    private readonly RoomServiceClient roomClient;
    private readonly WebhookReceiver webhookReceiver;
    private readonly ILogger<LiveKitService> logger;

    public LiveKitService(IOptions<LiveKitOptions> liveKitOptions, ILogger<LiveKitService> logger)
    {
        options = liveKitOptions.Value;
        this.logger = logger;

        // Ayarlar açılışta kontrol edildi (LiveKitServiceRegistration). Hangi LiveKit'in çalıştığı log'da görünsün.
        logger.LogInformation("LiveKit: {Mode} ({ServerUrl})", options.UseCloud ? "Cloud" : "Docker", options.ServerUrl);

        roomClient = new RoomServiceClient(options.ServerUrl, options.ApiKey, options.ApiSecret);
        webhookReceiver = new WebhookReceiver(options.ApiKey, options.ApiSecret);
    }

    public async Task PingAsync(CancellationToken cancellationToken = default)
    {
        // Olmayan bir oda sorulur: cevap boş liste, süren toplantı sayısından etkilenmez. Hata yakalanmaz.
        var request = new ListRoomsRequest();
        request.Names.Add("health-check");

        // Kütüphanenin bu metodu iptal almıyor; 10 saniyelik sınır WaitAsync ile işler
        await roomClient.ListRooms(request).WaitAsync(cancellationToken);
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

    public async Task<bool> IsInRoomAsync(string roomName, Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            await roomClient.GetParticipant(new RoomParticipantIdentity { Room = roomName, Identity = userId.ToString() });
            return true;
        }
        catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
        {
            // Oda kapanmış ya da kişi odada değil
            return false;
        }
    }

    public LiveKitJoinInfo CreateJoinInfo(string roomName, Guid userId, string displayName)
    {
        // Sadece BU odaya girebilen bilet. Yayın (kamera, mikrofon, ekran) ve izleme izni var;
        // oda yönetme yetkisi (RoomAdmin) YOK: sessize alma ve çıkarma API'den, yetki kontrolüyle yapılır.
        // Kendi adını ve özelliklerini değiştirme izni de (CanUpdateOwnMetadata) YOK: biri adını "Selim Ertürk"
        // yapamasın diye. El kaldırma bu yüzden API üzerinden (SetHandRaisedAsync).
        string token = new AccessToken(options.ApiKey, options.ApiSecret)
            .WithIdentity(userId.ToString())
            .WithName(displayName)
            .WithGrants(new VideoGrants
            {
                RoomJoin = true,
                Room = roomName,
                CanPublish = true,
                CanSubscribe = true,
                CanPublishData = true      // Emoji tepkileri odadaki herkese veri mesajı olarak gider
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

        return new LiveKitWebhookEvent(webhookEvent.Id, webhookEvent.Event, webhookEvent.Room?.Name, userId, occurredAt, webhookEvent.Participant?.Sid);
    }

    // =====================================================================
    // ODA YÖNETİMİ
    // "Kişi odada yok" ya da "oda yok" hatası (Not_Found) sorun sayılmaz: istenen sonuç zaten gerçekleşmiş.
    // =====================================================================

    public async Task<bool> MuteTrackAsync(string roomName, Guid userId, MeetingTrackKind kind, CancellationToken cancellationToken = default)
    {
        ParticipantInfo? participant = await GetParticipantAsync(roomName, userId);
        if (participant is null)
        {
            return false;
        }

        bool mutedAny = false;
        foreach (TrackInfo track in participant.Tracks.Where(t => !t.Muted && Matches(t.Source, kind)))
        {
            await MuteAsync(roomName, participant.Identity, track.Sid);
            mutedAny = true;
        }

        return mutedAny;
    }

    public async Task<int> MuteAllMicrophonesAsync(string roomName, Guid exceptUserId, CancellationToken cancellationToken = default)
    {
        ListParticipantsResponse response;
        try
        {
            response = await roomClient.ListParticipants(new ListParticipantsRequest { Room = roomName });
        }
        catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
        {
            return 0;
        }

        string exceptIdentity = exceptUserId.ToString();
        int count = 0;
        foreach (ParticipantInfo participant in response.Participants.Where(p => p.Identity != exceptIdentity))
        {
            foreach (TrackInfo track in participant.Tracks.Where(t => !t.Muted && t.Source == TrackSource.Microphone))
            {
                await MuteAsync(roomName, participant.Identity, track.Sid);
                count++;
            }
        }

        return count;
    }

    public async Task RemoveParticipantAsync(string roomName, Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            await roomClient.RemoveParticipant(new RoomParticipantIdentity { Room = roomName, Identity = userId.ToString() });
        }
        catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
        {
            // Zaten odada değil
        }
    }

    public async Task DeleteRoomAsync(string roomName, CancellationToken cancellationToken = default)
    {
        try
        {
            await roomClient.DeleteRoom(new DeleteRoomRequest { Room = roomName });
        }
        catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
        {
            // Oda zaten kapanmış
        }
    }

    public async Task SetHandRaisedAsync(string roomName, Guid userId, bool raised, CancellationToken cancellationToken = default)
    {
        var request = new UpdateParticipantRequest { Room = roomName, Identity = userId.ToString() };

        // Boş değer = özelliği sil (LiveKit kuralı)
        request.Attributes[HandAttribute] = raised ? "1" : string.Empty;

        try
        {
            await roomClient.UpdateParticipant(request);
        }
        catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
        {
            // Odada değil: kaldırılacak el yok
        }
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlySet<Guid>>> GetActiveRoomsAsync(CancellationToken cancellationToken = default)
    {
        // Hata yakalanmaz: LiveKit'e ulaşılamıyorsa temizlik işi hiçbir şeye dokunmadan başarısız olmalı
        ListRoomsResponse rooms = await roomClient.ListRooms(new ListRoomsRequest());

        var result = new Dictionary<string, IReadOnlySet<Guid>>();
        foreach (Room room in rooms.Rooms)
        {
            var userIds = new HashSet<Guid>();
            try
            {
                ListParticipantsResponse participants = await roomClient.ListParticipants(new ListParticipantsRequest { Room = room.Name });
                foreach (ParticipantInfo participant in participants.Participants)
                {
                    if (Guid.TryParse(participant.Identity, out Guid userId))
                    {
                        userIds.Add(userId);
                    }
                }
            }
            catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
            {
                continue;   // Oda listelendikten hemen sonra kapandı
            }

            result[room.Name] = userIds;
        }

        return result;
    }

    // ---------- yardımcılar ----------

    private async Task<ParticipantInfo?> GetParticipantAsync(string roomName, Guid userId)
    {
        try
        {
            return await roomClient.GetParticipant(new RoomParticipantIdentity { Room = roomName, Identity = userId.ToString() });
        }
        catch (TwirpException exception) when (exception.Type == global::Twirp.ErrorCode.Not_Found)
        {
            return null;
        }
    }

    private async Task MuteAsync(string roomName, string identity, string trackSid)
    {
        await roomClient.MutePublishedTrack(new MuteRoomTrackRequest
        {
            Room = roomName,
            Identity = identity,
            TrackSid = trackSid,
            Muted = true
        });
    }

    private static bool Matches(TrackSource source, MeetingTrackKind kind)
    {
        switch (kind)
        {
            case MeetingTrackKind.Microphone:
                return source == TrackSource.Microphone;
            case MeetingTrackKind.Camera:
                return source == TrackSource.Camera;
            case MeetingTrackKind.ScreenShare:
                return source == TrackSource.ScreenShare || source == TrackSource.ScreenShareAudio;
            default:
                return false;
        }
    }
}