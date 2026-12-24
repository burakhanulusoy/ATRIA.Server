using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Assistant.Commands;
using ATRIA.Application.Features.Assistant.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Assistant;

// Mesajlar > Atria Asistan (onaylı AssistantChat2, AssistantHelp ve AssistantStates2 tasarımları).
// KİM: Şirketteki herkes, sadece KENDİ sohbeti. Hiçbir uçta kişi Id'si alınmaz: müdür de başkasının sohbetini okuyamaz.
// Canlı: SignalR AssistantChanged { unreadCount, newMessageTitle, newMessageText }.
public static class AssistantEndpoints
{
    public static void MapAssistantEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder assistant = app.MapGroup("/api/assistant")
            .WithTags("Assistant")
            .RequireAuthorization(Policies.CompanyUser);


        // GET /api/assistant
        // NE YAPAR: Okunmamış sayısı, son mesajın başlığı ve saati, sessizde mi.
        // ANGULAR: Sohbet listesinin en üstündeki "Atria Asistan" satırı.
        assistant.MapGet("", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAssistantSummaryQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/assistant/help
        // NE YAPAR: "Neler yapabilirim?" penceresinin dört başlığı ve örnekleri.
        // ANGULAR: Yazı kutusunun üstündeki düğme ve action.kind OpenAssistantHelp. Örnekte question doluysa o hazır soru
        //          gönderilir; needsInput true ise metin yazı kutusuna gelir (imleç "…" yerinde); ikisi de değilse hemen sorulur.
        //          asking.canAsk false iken düğme görünmez.
        assistant.MapGet("/help", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAssistantHelpQuery(), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/assistant/messages?beforeSequence=&take=
        // NE YAPAR: Mesajlar, eskiden yeniye (varsayılan 50). welcome doluysa sohbetin başıdır, en üste yazılır.
        // ANGULAR: Sohbet açılınca parametresiz; yukarı kaydırınca beforeSequence = ekrandaki en eski mesajın sequence'ı.
        //          Kartın düğmesi action.kind'a göre: OpenTask ve OpenMeetingMinutes'ta targetId açılır.
        //          sources: cevabın altındaki kaynak bağlantıları, aynı kurala göre açılır.
        //          sources dolu ve lines boşsa title cevabın kendisidir, kalın yazılmaz. Aynı label'lı satırlar tek başlık altında durur.
        //          suggestion doluysa altında o hazır sorunun düğmesi görünür.
        //          draft doluysa hazırlanan yazıdır: satırları korunur, "Kopyala" sadece draft'ı kopyalar; note en altta küçük yazar.
        //          asking.canAsk false ise yazı kutusunun yerinde closedTitle ve closedText yazar.
        //          asking.maxLength (4.000): 500 karakter kala sayaç çıkar.
        //          asking.quota: yan paneldeki "Bugünkü soru hakkın" (left, dailyLimit); boşsa gösterilmez.
        //          canRate true ise cevabın altında 👍 ve 👎, rating seçili olanı gösterir.
        assistant.MapGet("/messages", async (long? beforeSequence, int? take, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAssistantMessagesQuery(beforeSequence, take), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/assistant/questions   gövde: { "question": "LeaveBalance" }   (LeaveBalance, WeekTasks, OnLeaveToday, LastMeeting)
        //                             ya da gövde: { "text": "Giriş ekranı için ne karar almıştık?" }   (en fazla 4.000 karakter)
        // NE YAPAR: Soruyu ve cevabını sohbete yazar. Hazır soru yapay zekâ kapalıyken de çalışır, haktan düşmez.
        //           Yazılan soruda cevap sadece kişinin GÖREBİLDİĞİ toplantı özetlerinden çıkar, kaynağı yazar; izin ve
        //           görev sorusunun cevabını kod yazar. Son yarım saatin toplantı soruları ve hazırlanan yazılar hatırlanır.
        //           Yazı yardımı, toplantıdan yazı, toplantıya hazırlık ve gündem de buradan istenir; yazıyı Asistan göndermez.
        //           T.C. kimlik, kart ve IBAN numaraları yapay zekâya gitmeden gizlenir, hazırlanan yazıda geri konur.
        //           Cevap verilemezse ya da günlük hak bittiyse 409 ve sohbete hiçbir şey yazılmaz.
        // ANGULAR: Hazır düğmeler ve yazı kutusu. Yazılan soruda cevap gelene kadar "Toplantılarına bakıyorum" görünür.
        // CEVAP: { question: mesaj, answer: mesaj, asking: yazı kutusunun yeni durumu (kalan hak) }
        assistant.MapPost("/questions", async (AskAssistantCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/assistant/messages/{id}/rating   gövde: { "rating": "Liked" }   (Liked, Disliked)
        // NE YAPAR: Cevaba 👍 ya da 👎 verir; yeniden gönderilirse oy değişir. Uygulama sahibi sadece toplam yüzdeyi görür.
        // ANGULAR: canRate true olan mesajlarda. Disliked'tan sonra altında "Teşekkürler, kaydettim." yazar.
        assistant.MapPut("/messages/{id:guid}/rating", async (Guid id, RateAssistantAnswerCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { MessageId = id }, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/assistant/read   gövde: { "sequence": 42 }
        // NE YAPAR: Bu mesaja kadar hepsini okundu yapar.
        // ANGULAR: Sohbet açıkken görünen son mesajın sequence'ı.
        assistant.MapPut("/read", async (MarkAssistantReadCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/assistant/settings   gövde: { "isMuted": true }
        // NE YAPAR: Sohbeti sessize alır ya da açar. Mesajlar gelmeye devam eder.
        // ANGULAR: Yan paneldeki "Sohbeti sessize al". Sessizdeyken ses ve masaüstü bildirimi yok, rozet var.
        assistant.MapPut("/settings", async (UpdateAssistantSettingsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });


        // DELETE /api/assistant/messages   (gövde yok)
        // NE YAPAR: "Sohbeti temizle": bütün mesajları gerçekten siler, geri alınamaz.
        // ANGULAR: Yan paneldeki "Sohbeti temizle", onay penceresinden sonra.
        assistant.MapDelete("/messages", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ClearAssistantChatCommand(), cancellationToken);
            return response.ToHttpResult();
        });
    }
}