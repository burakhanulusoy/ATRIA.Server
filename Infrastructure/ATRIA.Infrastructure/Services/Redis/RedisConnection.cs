using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace ATRIA.Infrastructure.Services.Redis;

// API'nin Redis'e giden TEK bağlantısı. Redis'i kullanan her yer bağlantıyı buradan ister, kimse kendisi bağlanmaz:
// bir bağlantı aynı anda binlerce işi taşır, her iş için yenisini açmak yavaş olurdu. Bu yüzden Singleton.
//
// - İlk istendiğinde kurulur (API'nin açılışını bekletmez).
// - Redis kapalıysa API yine çalışır; bağlantı arka planda yeniden denenir ve Redis gelince kendiliğinden kurulur.
public class RedisConnection(IOptions<RedisConnectionOptions> options, ILogger<RedisConnection> logger) : IAsyncDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(2);

    // Aynı anda iki istek gelirse bağlantı yine bir kez kurulsun
    private readonly SemaphoreSlim gate = new(1, 1);
    private IConnectionMultiplexer? connection;

    public bool IsEnabled
    {
        get { return options.Value.IsEnabled; }
    }

    public async Task<IConnectionMultiplexer> GetAsync(CancellationToken cancellationToken = default)
    {
        if (connection is not null)
        {
            return connection;
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            connection ??= await ConnectAsync();
            return connection;
        }
        finally
        {
            gate.Release();
        }
    }



    // Canlı sinyaller (SignalR) için: yayın hattı gerçekten açıksa bağlantıyı verir, kapalıysa beklemeden hata verir.
    // SignalR bağlantıyı alınca kanallara bir kez abone olur. Kapalı bağlantı verilseydi abonelik kurulamaz, Redis gelse de
    // bir daha denenmezdi; hata alınca bağlantıyı sonraki sinyalde yeniden ister.
    public async Task<IConnectionMultiplexer> GetForSignalsAsync()
    {
        IConnectionMultiplexer current = await GetAsync();
        await current.GetSubscriber().PingAsync();
        return current;
    }




    public async ValueTask DisposeAsync()
    {
        if (connection is not null)
        {
            await connection.DisposeAsync();
        }

        gate.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task<IConnectionMultiplexer> ConnectAsync()
    {
        if (!IsEnabled)
        {
            throw new InvalidOperationException("Redis kapalı: Secrets.json'da 'Redis:Endpoint' boş.");
        }

        var configuration = new ConfigurationOptions
        {
            EndPoints = { options.Value.Endpoint },
            Password = options.Value.Password,
            ClientName = "atria-api",
            ConnectTimeout = (int)ConnectTimeout.TotalMilliseconds,
            AsyncTimeout = (int)CommandTimeout.TotalMilliseconds,

            AbortOnConnectFail = false,             // İlk denemede ulaşamazsa hata verme, denemeye devam et
            BacklogPolicy = BacklogPolicy.FailFast  // Bağlantı yokken komutları bekletme: istekler takılmasın, hemen hata alsın
        };

        IConnectionMultiplexer newConnection = await ConnectionMultiplexer.ConnectAsync(configuration);
        newConnection.ConnectionFailed += OnConnectionFailed;
        newConnection.ConnectionRestored += OnConnectionRestored;

        if (newConnection.IsConnected)
        {
            logger.LogInformation("Redis'e bağlanıldı.");
        }
        else
        {
            logger.LogWarning("Redis'e bağlanılamadı, arka planda yeniden denenecek.");
        }

        return newConnection;
    }

    private void OnConnectionFailed(object? sender, ConnectionFailedEventArgs args)
    {
        if (args.ConnectionType == ConnectionType.Interactive)   // Redis iki hat açar (komut, yayın); bir kez yazmak yeter
        {
            logger.LogWarning("Redis bağlantısı koptu ({Reason}), arka planda yeniden denenecek.", args.FailureType);
        }
    }

    private void OnConnectionRestored(object? sender, ConnectionFailedEventArgs args)
    {
        if (args.ConnectionType == ConnectionType.Interactive)
        {
            logger.LogInformation("Redis bağlantısı yeniden kuruldu.");
        }
    }
}