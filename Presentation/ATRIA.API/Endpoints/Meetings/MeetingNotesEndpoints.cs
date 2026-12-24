using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.MeetingNotes.Commands;
using ATRIA.Application.Features.MeetingNotes.Queries;
using ATRIA.Domain.Constants;
using MediatR;

namespace ATRIA.API.Endpoints.Meetings;

// TOPLANTIDA NOT ALMA (onaylı MeetingNotes, MeetingConsent ve MeetingNotesStates tasarımları).
// Her toplantıda kapalı başlar. Yönetici açar, kişi KENDİ sesi için ayrıca kabul eder. Bütün uçlar güncel durumu döner.
// Canlı: SignalR MeetingNotesChanged gelince GET ile yeniden istenir. Yönetici değişince (MeetingOwnerChanged) de istenir.
public static class MeetingNotesEndpoints
{
    public static void MapMeetingNotesEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder notes = app.MapGroup("/api/meetings/{id:guid}/notes")
            .WithTags("Meetings")
            .RequireAuthorization(Policies.CompanyUser);


        // GET /api/meetings/{id}/notes
        // NE YAPAR: Not alınıyor mu, kişinin kendi cevabı, sorulacak mı ve kabul edilecek yazı. Yöneticide ayrıca owner bölümü.
        // KİM: İçerideki herkes. Kimin kabul etmediği hiç dönmez; sayı ancak odada 4 kişi varken ve sadece yöneticide.
        // ANGULAR: Odaya girince çağır. isVisible false ise hiçbir şey gösterme; shouldAsk true ise onay penceresini aç.
        notes.MapGet("", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetMeetingNotesQuery(id), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/meetings/{id}/notes/start   gövde: { "noticeVersion": 1 }
        // NE YAPAR: Not almayı başlatır; odadaki herkese kendi sesi için soru gider. Başlatanın kendi sesi de açılır.
        //           Gizli toplantıda, yapay zekâsı kapalı ya da aylık hakkı dolmuş şirkette 409.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: "Not almayı başlat" > "Not alma başlasın mı?" penceresindeki "Başlat" (yazı notice.items).
        notes.MapPost("/start", async (Guid id, StartNotesBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new StartMeetingNotesCommand(id, body.NoticeVersion), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/meetings/{id}/notes/stop   (gövde yok)
        // NE YAPAR: Not almayı durdurur. O ana kadar konuşulanlar özete girer, toplantı sürerken yeniden başlatılabilir.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: "Not almayı durdur" ve "Not alma devam etsin mi?" penceresindeki "Durdur".
        notes.MapPost("/stop", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new StopMeetingNotesCommand(id), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/meetings/{id}/notes/continue   (gövde yok)
        // NE YAPAR: 2 saatte bir gelen "Not alma devam etsin mi?" sorusunu cevaplar; 2 saat baştan sayılır.
        // KİM: Toplantının yöneticisi.
        // ANGULAR: owner.answerBy doluyken açılan penceredeki "Devam et". O saate kadar cevap gelmezse not alma durur.
        notes.MapPost("/continue", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ContinueMeetingNotesCommand(id), cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/meetings/{id}/notes/consent   gövde: { "accepted": true, "noticeVersion": 1 }
        // NE YAPAR: Kişinin kendi sesi için cevabı. Toplantı boyunca geçerlidir, istediği an değiştirir.
        //           accepted false iken noticeVersion gerekmez.
        // KİM: İçerideki herkes, sadece kendisi için.
        // ANGULAR: "Kabul ediyorum" / "İstemiyorum"; sonra "Vazgeçtim" (false) ve "Notlara katıl" (true).
        notes.MapPut("/consent", async (Guid id, NotesConsentBody body, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DecideMeetingNotesCommand(id, body.Accepted, body.NoticeVersion), cancellationToken);
            return response.ToHttpResult();
        });





        // POST /api/meetings/{id}/notes/audio?partId=...&startedAgoMs=8200&hasLostSpeech=false
        // GÖVDE: WAV dosyasının kendisi (16 kHz, tek kanal, 16 bit, en fazla 30 saniye)
        // NE YAPAR: Kişinin bir seferde söylediğini yazıya çevirip şifreli saklar. Ses diske yazılmaz, yazısı cevapta dönmez.
        // KİM: Kendi sesi için kabul etmiş ve o an odada olan kişi. Sunucu her parçada yeniden kontrol eder.
        // CEVAP: outcome Saved → sesi sil. TryAgain → en fazla 10 dakika sakla, birkaç saniyede bir yeniden gönder ve
        //        "Not alma duraklatıldı" göster. Discarded → sesi sil, GET ile durumu yeniden iste.
        //        isSoundPoor true ise "Sesin bozuk geliyor" uyarısı.
        // ANGULAR: Konuşma arasından böl (örneği wwwroot/dev/notes-test.html). partId her parça için bir kez üretilir, yeniden
        //          gönderirken aynısı kullanılır. 10 dakikayı geçtiği için silinen parça varsa sonraki istekte hasLostSpeech true.
        notes.MapPost("/audio", async (
            Guid id, Guid partId, int startedAgoMs, bool? hasLostSpeech,
            HttpRequest request, IMediator mediator, CancellationToken cancellationToken) =>
        {
            byte[] wav = await request.ReadBytesAsync(WavAudio.ByteCount(MeetingNotesLimits.MaxPartSeconds), cancellationToken);
            var response = await mediator.Send(
                new SendMeetingAudioCommand(id, partId, startedAgoMs, hasLostSpeech ?? false, wav), cancellationToken);
            return response.ToHttpResult();
        });







    }

    public record StartNotesBody(int NoticeVersion);
    public record NotesConsentBody(bool? Accepted, int? NoticeVersion);
}