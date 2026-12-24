using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.Assistant.Commands;
using ATRIA.Application.Features.Assistant.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.Assistant;

// Mesajlar > Atria Asistan (onaylı AssistantChat ve AssistantStates tasarımları).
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


        // GET /api/assistant/messages?beforeSequence=&take=
        // NE YAPAR: Mesajlar, eskiden yeniye (varsayılan 50). welcome doluysa sohbetin başıdır, en üste yazılır.
        // ANGULAR: Sohbet açılınca parametresiz; yukarı kaydırınca beforeSequence = ekrandaki en eski mesajın sequence'ı.
        //          Kartın düğmesi action.kind'a göre: OpenTask ve OpenMeetingMinutes'ta targetId açılır.
        assistant.MapGet("/messages", async (long? beforeSequence, int? take, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetAssistantMessagesQuery(beforeSequence, take), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/assistant/questions   gövde: { "question": "LeaveBalance" }   (LeaveBalance, WeekTasks, OnLeaveToday)
        // NE YAPAR: Hazır düğmenin sorusunu ve cevabını sohbete yazar. Yapay zekâ kapalıyken de çalışır.
        // ANGULAR: "Kaç gün iznim kaldı?", "Bu hafta görevlerim ne?", "Bugün kim izinli?" düğmeleri.
        // CEVAP: { question: mesaj, answer: mesaj }
        assistant.MapPost("/questions", async (AskAssistantCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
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