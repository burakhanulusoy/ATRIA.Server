using ATRIA.API.Logging;
using ATRIA.Application.Behaviors;
using ATRIA.Infrastructure.Services.Sms;
using Serilog;
using Serilog.Events;
using Serilog.Filters;
using System.Globalization;

namespace ATRIA.API.Registrations;

// Hata kaydı (Serilog). Kod her yerde ILogger ile yazar, Serilog'u sadece bu proje bilir.
// Nereye: konsol, günlük dosya (logs/atria-20261223.log, 30 gün) ve Seq (Logs:SeqUrl doluysa).
// İşlem kaydıyla (AuditLogs) karışmasın: o "kim ne yaptı" (müdür görür), bu "uygulamada ne bozuldu" (sadece biz görürüz).
// Kararlar: proje notları, "Hata kaydı ve temizlik kararları (23 Aralık 2026)".
public static class LoggingRegistrations
{
    private const string StartupFilePath = "logs/startup-.log";
    private const long FileSizeLimitBytes = 100L * 1024 * 1024;   // Dolunca aynı günün ikinci dosyası açılır

    private const string ConsoleTemplate = "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}";
    private const string FileTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {RequestCode} {Message:lj} | {SourceContext} | kişi {UserId} | şirket {CompanyId}{NewLine}{Exception}";

    // Uygulama kurulmadan önceki kayıt: ör. bir ayar eksik diye kurulum yarıda kalırsa sebebi logs/startup-20261223.log
    // dosyasında kalır. Kurulum bitince yerini aşağıdaki asıl kayıt alır (ör. "veritabanı kapalı" hatası oraya yazılır).
    public static Serilog.ILogger CreateStartupLogger()
    {
        return new LoggerConfiguration()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .WriteTo.Console(outputTemplate: ConsoleTemplate, formatProvider: CultureInfo.InvariantCulture)
            .WriteTo.File(StartupFilePath, LogEventLevel.Error, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 10,
                formatProvider: CultureInfo.InvariantCulture)
            .CreateBootstrapLogger();
    }

    public static void AddLogging(this WebApplicationBuilder builder)
    {
        LogOptions options = builder.Configuration.GetSection(LogOptions.SectionName).Get<LogOptions>() ?? new LogOptions();
        string filePath = Path.Combine(builder.Environment.ContentRootPath, options.FilePath);

        builder.Services.AddSerilog((services, logger) => logger
            .ReadFrom.Configuration(builder.Configuration)   // Seviyeler: appsettings > Serilog:MinimumLevel
            .Enrich.FromLogContext()
            .Enrich.With(new RequestLogEnricher(services.GetRequiredService<IHttpContextAccessor>()))
            .Enrich.WithProperty("Application", "Atria")
            .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
            .WriteTo.Console(outputTemplate: ConsoleTemplate, formatProvider: CultureInfo.InvariantCulture)
            .WriteTo.Logger(permanent => ConfigurePermanent(permanent, options, filePath)));
    }

    // İstek başına TEK satır: "GET /api/people 200, 45 ms". Adresin ? sonrası yazılmaz (SignalR token'ı orada gelir).
    public static void UseRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "{RequestMethod} {RequestPath} {StatusCode}, {Elapsed:0} ms";
            options.GetLevel = PickLevel;
        });
    }

    // Kalıcı yerler: dosya ve Seq. Geliştirmedeki SMS kodu (LogCodeSender) buraya HİÇ yazılmaz, sadece konsolda görünür.
    private static void ConfigurePermanent(LoggerConfiguration permanent, LogOptions options, string filePath)
    {
        permanent
            .MinimumLevel.Verbose()   // Seviyeyi yukarıdaki asıl ayar belirler, burada ikinci kez elenmez
            .Filter.ByExcluding(Matching.FromSource<LogCodeSender>())
            .WriteTo.File(filePath,
                outputTemplate: FileTemplate,
                formatProvider: CultureInfo.InvariantCulture,
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: null,
                retainedFileTimeLimit: TimeSpan.FromDays(options.RetainedDays));

        if (!string.IsNullOrWhiteSpace(options.SeqUrl))
        {
            permanent.WriteTo.Seq(options.SeqUrl, apiKey: options.SeqApiKey);
        }
    }

    private static LogEventLevel PickLevel(HttpContext context, double elapsedMs, Exception? exception)
    {
        int statusCode = context.Response.StatusCode;
        if (exception is not null || statusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        // Saatlerce açık kalan canlı bağlantı, kendini yenileyen Hangfire paneli ve sağlık kontrolü: yazılmaz
        PathString path = context.Request.Path;
        if (path.StartsWithSegments("/hubs") || path.StartsWithSegments("/hangfire") || path.StartsWithSegments("/health"))
        {
            return LogEventLevel.Debug;
        }

        // Diğer 4xx'ler ve yavaş istekler göze çarpsın. İkisi olağandır: 401 (süresi dolan token yenilenir) ve
        // 499 (kişi sayfadan ayrıldı, tarayıcı isteği yarıda kesti).
        bool isRejected = statusCode >= StatusCodes.Status400BadRequest
            && statusCode is not (StatusCodes.Status401Unauthorized or StatusCodes.Status499ClientClosedRequest);
        bool isSlow = elapsedMs >= SlowRequest.ThresholdMs;
        return isRejected || isSlow ? LogEventLevel.Warning : LogEventLevel.Information;
    }
}