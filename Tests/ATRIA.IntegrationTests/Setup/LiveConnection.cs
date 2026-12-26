using ATRIA.Application.Contracts.Realtime;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using System.Threading.Channels;

namespace ATRIA.IntegrationTests.Setup;

// Açık bir sekmenin canlı bağlantısı (SignalR, /hubs/app). Ofis ekranının aldığı "durumu değişti" sinyallerini dinler.
public sealed class LiveConnection : IAsyncDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);   // Sinyal bu sürede gelmezse test kalır

    private readonly Channel<PresenceChangedMessage> signals = Channel.CreateUnbounded<PresenceChangedMessage>();
    private readonly HubConnection connection;

    private LiveConnection(AtriaApi api, string accessToken)
    {
        connection = new HubConnectionBuilder()
            .WithUrl("https://localhost/hubs/app", options =>
            {
                // API ağda değil testin içinde çalışıyor: istekler doğrudan ona verilir. WebSocket gerçek ağ istediği için long polling.
                options.HttpMessageHandlerFactory = _ => api.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
            })
            .Build();

        connection.On<PresenceChangedMessage>(nameof(IAppClient.PresenceChanged), signal =>
        {
            signals.Writer.TryWrite(signal);
        });
    }

    public static async Task<LiveConnection> OpenAsync(AtriaApi api, string accessToken)
    {
        var live = new LiveConnection(api, accessToken);
        await live.connection.StartAsync();
        return live;
    }

    // Bu kişinin bu duruma geçtiği sinyal gelene kadar bekler
    public async Task WaitForAsync(Guid userId, PresenceStatus status)
    {
        using var timeout = new CancellationTokenSource(Patience);
        try
        {
            PresenceChangedMessage signal;
            do
            {
                signal = await signals.Reader.ReadAsync(timeout.Token);
            }
            while (signal.UserId != userId || signal.Status != status);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"'{status}' sinyali {Patience.TotalSeconds:0} saniyede gelmedi.");
        }
    }

    public ValueTask DisposeAsync()
    {
        return connection.DisposeAsync();
    }
}