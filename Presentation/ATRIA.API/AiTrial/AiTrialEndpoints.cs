using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Constants;

namespace ATRIA.API.AiTrial;

// TOPLANTI ÖZETİ DENEMESİ, SADECE GELİŞTİRME: /api/dev/ai-trial. Sayfası: /dev/ai-trial.html
// Denemeyi müdür açar; katılanlar Atria'ya GİRİŞ YAPMAZ, kendilerine özel bağlantıyla gelir. Bağlantı sadece bu
// denemeyi açar (3 saat), Atria'nın başka hiçbir ucunda işe yaramaz.
public static class AiTrialEndpoints
{
    private const string KeyHeader = "X-Trial-Key";
    private const int MaxGuests = 8;
    private const string InvalidLink = "Bu deneme bağlantısı geçersiz ya da süresi dolmuş.";

    public static void MapAiTrialEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/dev/ai-trial
        // NE YAPAR: Önce OpenAI anahtarını, bakiyeyi ve iki modeli dener (1 sentten az). Sonra odayı açar ve her kişiye
        //           özel bir bağlantı döner. Yeni deneme açılınca eskisinin bağlantıları çalışmaz.
        // KİM: Müdür.
        app.MapPost("/api/dev/ai-trial", async (
            CreateAiTrialRequest request,
            ICurrentUserService currentUser,
            AiTrialStore store,
            AiTrialOpenAiClient openAi,
            ILiveKitService liveKit,
            CancellationToken cancellationToken) =>
        {
            if (!currentUser.IsInRole(RoleNames.Manager))
            {
                return BaseResult<CreatedAiTrial>.Forbidden("Denemeyi sadece müdür açabilir.").ToHttpResult();
            }

            List<string> names = (request.Names ?? []).Select(Clean).Where(n => n.Length > 0).ToList();
            if (names.Count == 0 || names.Count > MaxGuests)
            {
                return BaseResult<CreatedAiTrial>.Fail($"1 ile {MaxGuests} arasında ad yazılmalı.").ToHttpResult();
            }

            if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count)
            {
                return BaseResult<CreatedAiTrial>.Fail("Aynı ad iki kez yazılmış. Ayırt etmek için soyadının baş harfini ekle.").ToHttpResult();
            }

            // Tarayıcı mikrofona sadece https'te (ya da localhost'ta) izin verir
            if (!Uri.TryCreate(request.PublicUrl, UriKind.Absolute, out Uri? publicUrl) || (publicUrl.Scheme != Uri.UriSchemeHttps && !publicUrl.IsLoopback))
            {
                return BaseResult<CreatedAiTrial>.Fail("publicUrl https ile başlayan ngrok adresi olmalı.").ToHttpResult();
            }

            try
            {
                await openAi.CheckAsync();
            }
            catch (AiTrialException exception)
            {
                return BaseResult<CreatedAiTrial>.Fail(exception.Message).ToHttpResult();
            }

            string title = Clean(request.Title);
            AiTrialRoom room = store.Create(title.Length > 0 ? title : "Deneme toplantısı", names);
            await liveKit.EnsureRoomAsync(room.RoomName, MaxGuests, cancellationToken);

            // Anahtar # işaretinden sonra: tarayıcı bu kısmı sunucuya göndermez, adres kayıtlarına düşmez
            string baseUrl = publicUrl.GetLeftPart(UriPartial.Authority);
            List<AiTrialLink> links = room.Guests
                .Select(g => new AiTrialLink(g.Name, g.IsHost, $"{baseUrl}/dev/ai-trial.html#{g.Key}"))
                .ToList();

            return BaseResult<CreatedAiTrial>.Success(new CreatedAiTrial(room.Title, links)).ToHttpResult();
        }).RequireAuthorization(Policies.CompanyUser)
        .WithTags("Dev");


        // Katılanların uçları. AllowAnonymous: token yok, kişiyi X-Trial-Key başlığındaki bağlantı anahtarı tanıtır.
        RouteGroupBuilder guest = app.MapGroup("/api/dev/ai-trial/guest")
            .WithTags("Dev")
            .AllowAnonymous();

        // GET /api/dev/ai-trial/guest/me
        // NE YAPAR: Bağlantının kime ait olduğunu söyler. KİM: Bağlantısı olan.
        guest.MapGet("/me", (HttpRequest request, AiTrialStore store) =>
        {
            if (!store.TryFind(request.Headers[KeyHeader], out AiTrialEntry? entry))
            {
                return BaseResult<AiTrialMe>.NotFound(InvalidLink).ToHttpResult();
            }

            return BaseResult<AiTrialMe>.Success(new AiTrialMe(entry.Guest.Name, entry.Guest.IsHost, entry.Room.Title)).ToHttpResult();
        });

        // POST /api/dev/ai-trial/guest/join   gövde: { "accepted": true }
        // NE YAPAR: Kişinin cevabını kaydeder ve LiveKit bileti verir. "Hayır" diyen de konuşup dinleyebilir,
        //           sadece sesi yazıya çevrilmez. KİM: Bağlantısı olan.
        guest.MapPost("/join", async (
            JoinAiTrialRequest body,
            HttpRequest request,
            AiTrialStore store,
            ILiveKitService liveKit,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryFind(request.Headers[KeyHeader], out AiTrialEntry? entry))
            {
                return BaseResult<AiTrialJoinResult>.NotFound(InvalidLink).ToHttpResult();
            }

            // Oda 5 dakika boş kalınca kapanır; geç gelen biri kapalı kapıya düşmesin diye burada da açılır (açıksa dokunmaz)
            await liveKit.EnsureRoomAsync(entry.Room.RoomName, MaxGuests, cancellationToken);

            entry.Guest.Accepted = body.Accepted;
            LiveKitJoinInfo joinInfo = liveKit.CreateJoinInfo(entry.Room.RoomName, entry.Guest.Id, entry.Guest.Name);

            return BaseResult<AiTrialJoinResult>.Success(new AiTrialJoinResult(joinInfo.ServerUrl, joinInfo.Token)).ToHttpResult();
        });

        // POST /api/dev/ai-trial/guest/audio?startedAgoMs=8200   gövde: WAV dosyasının kendisi
        // NE YAPAR: Bir ses parçasını yazıya çevirip metne ekler. Ses diske yazılmaz, istek bitince bellekten de gider.
        //           startedAgoMs: konuşma kaç milisaniye önce başladı (bilgisayar saatleri farklı olabilir diye saat değil).
        // KİM: "Kabul ediyorum" diyen katılımcı.
        guest.MapPost("/audio", async (int startedAgoMs, HttpRequest request, AiTrialStore store, AiTrialOpenAiClient openAi) =>
        {
            DateTime startedAt = DateTime.UtcNow.AddMilliseconds(-Math.Clamp(startedAgoMs, 0, 120_000));

            if (!store.TryFind(request.Headers[KeyHeader], out AiTrialEntry? entry))
            {
                return BaseResult<AiTrialAudioResult>.NotFound(InvalidLink).ToHttpResult();
            }

            if (entry.Guest.Accepted != true)
            {
                return BaseResult<AiTrialAudioResult>.Conflict("Onay verilmediği için ses alınmadı.").ToHttpResult();
            }

            byte[]? wav = await ReadLimitedAsync(request, WavAudio.MaxBytes);
            double? seconds = wav is null ? null : WavAudio.ReadSeconds(wav);
            if (wav is null || seconds is null)
            {
                return BaseResult<AiTrialAudioResult>.Fail("Ses parçası beklenen biçimde değil.").ToHttpResult();
            }

            if (!entry.Room.TryBeginAudio(seconds.Value))
            {
                return BaseResult<AiTrialAudioResult>.Conflict("Toplantı bitti ya da deneme süresi doldu.").ToHttpResult();
            }

            try
            {
                List<string> names = entry.Room.Guests.Select(g => g.Name).ToList();
                (string text, decimal cost) = await openAi.TranscribeAsync(wav, entry.Room.Title, names);
                entry.Room.CompleteAudio(entry.Guest, startedAt, seconds.Value, text, cost);

                return BaseResult<AiTrialAudioResult>.Success(new AiTrialAudioResult(text)).ToHttpResult();
            }
            catch (AiTrialException exception)
            {
                entry.Room.FailAudio(seconds.Value);
                return BaseResult<AiTrialAudioResult>.Fail(exception.Message).ToHttpResult();
            }
            catch
            {
                entry.Room.FailAudio(seconds.Value);
                throw;
            }
        });

        // GET /api/dev/ai-trial/guest/state?after=12
        // NE YAPAR: Durum, kim bağlı, yeni konuşma satırları, tahmini masraf ve hazırsa özet. Sayfa 3 saniyede bir ister.
        // KİM: Bağlantısı olan.
        guest.MapGet("/state", (int after, HttpRequest request, AiTrialStore store) =>
        {
            if (!store.TryFind(request.Headers[KeyHeader], out AiTrialEntry? entry))
            {
                return BaseResult<AiTrialState>.NotFound(InvalidLink).ToHttpResult();
            }

            entry.Guest.LastSeenAt = DateTime.UtcNow;
            return BaseResult<AiTrialState>.Success(entry.Room.GetState(after)).ToHttpResult();
        });

        // POST /api/dev/ai-trial/guest/finish   (gövde yok)
        // NE YAPAR: Ses almayı durdurur ve özeti arka planda hazırlatır; sonuç /state cevabında gelir. KİM: Yönetici.
        guest.MapPost("/finish", (HttpRequest request, AiTrialStore store, AiTrialSummaryRunner runner) =>
        {
            if (!store.TryFind(request.Headers[KeyHeader], out AiTrialEntry? entry))
            {
                return BaseResult<object>.NotFound(InvalidLink).ToHttpResult();
            }

            if (!entry.Guest.IsHost)
            {
                return BaseResult<object>.Conflict("Toplantıyı sadece yönetici bitirebilir.").ToHttpResult();
            }

            if (!entry.Room.TryStartSummary())
            {
                return BaseResult<object>.Conflict("Özet zaten hazırlanıyor ya da hazır.").ToHttpResult();
            }

            _ = Task.Run(() => runner.RunAsync(entry.Room));   // Beklenmez; hataları RunAsync kendisi yakalar
            return BaseResult<object>.Success().ToHttpResult();
        });
    }

    // Ad ve başlık yapay zekâya ipucu olarak gider: OpenAI satır sonu ile < ve > işaretini kabul etmiyor
    private static string Clean(string? text)
    {
        string cleaned = new string((text ?? string.Empty).Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim();
        return cleaned.Length > 60 ? cleaned[..60] : cleaned;
    }

    // Gövdeyi en fazla maxBytes kadar okur; daha büyükse null
    private static async Task<byte[]?> ReadLimitedAsync(HttpRequest request, int maxBytes)
    {
        if (request.ContentLength is null || request.ContentLength > maxBytes)
        {
            return null;
        }

        using var buffer = new MemoryStream((int)request.ContentLength.Value);
        await request.Body.CopyToAsync(buffer, request.HttpContext.RequestAborted);
        return buffer.ToArray();
    }
}