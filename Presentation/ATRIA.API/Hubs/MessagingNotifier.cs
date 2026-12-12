using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Messaging.Results;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

public class MessagingNotifier(IHubContext<AppHub, IAppClient> hubContext) : IMessagingNotifier
{
    public async Task MessageCreatedAsync(MessageAudience audience, MessageResult message)
    {
        await GetClients(audience).MessageCreated(message);
    }

    public async Task ConversationReadAsync(MessageAudience audience, ConversationReadMessage message)
    {
        await GetClients(audience).ConversationRead(message);
    }

    public async Task UserTypingAsync(MessageAudience audience, TypingMessage message)
    {
        await GetClients(audience).UserTyping(message);
    }

    // Alıcı seçimi tek yerde: UserIds yoksa şirketin grubu, varsa sadece o kişiler (bütün sekmeleriyle).
    // Dönen IAppClient, seçilen alıcılara mesaj gönderen bir "vekil" nesne.
    private IAppClient GetClients(MessageAudience audience)
    {
        if (audience.UserIds is null)
        {
            return hubContext.Clients.Group(AppHub.CompanyGroup(audience.CompanyId));
        }

        List<string> userIds = audience.UserIds.Select(id => id.ToString()).ToList();
        return hubContext.Clients.Users(userIds);
    }
    public async Task MessageUpdatedAsync(MessageAudience audience, MessageResult message)
    {
        await GetClients(audience).MessageUpdated(message);
    }

    public async Task ReactionsChangedAsync(MessageAudience audience, ReactionsChangedMessage message)
    {
        await GetClients(audience).ReactionsChanged(message);
    }

    public async Task PinsChangedAsync(MessageAudience audience, PinsChangedMessage message)
    {
        await GetClients(audience).PinsChanged(message);
    }



}