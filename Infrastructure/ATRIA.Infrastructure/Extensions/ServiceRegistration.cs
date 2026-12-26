using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Options;
using ATRIA.Infrastructure.Options;
using ATRIA.Infrastructure.Services.Auth;
using ATRIA.Infrastructure.Services.BackgroundJobs;
using ATRIA.Infrastructure.Services.CurrentUser;
using ATRIA.Infrastructure.Services.Email;
using ATRIA.Infrastructure.Services.Encryption;
using ATRIA.Infrastructure.Services.Export;
using ATRIA.Infrastructure.Services.Jwt;
using ATRIA.Infrastructure.Services.Presence;
using ATRIA.Infrastructure.Services.Storage;
using Azure.Storage.Blobs;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using IRequestContext = ATRIA.Application.Contracts.Infrastructure.IRequestContext;

namespace ATRIA.Infrastructure.Extensions;

// Infrastructure katmanının servislerini DI'a kaydeder. Persistence'takiyle aynı mantık.
public static class ServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // IHttpContextAccessor'ı kullanılabilir yapar (ASP.NET Core bunu varsayılan olarak kaydetmez).
        services.AddHttpContextAccessor();

        // Scoped: her HTTP isteği için bir tane. İstek bitince atılır.
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddScoped<IRequestContext, RequestContext>();   // İsteğin IP'si ve cihazı (işlem kaydı)

        // ---------- JWT ----------
        // Secrets.json'daki "JwtOptions" bölümünü JwtOptions sınıfına bağla; IOptions<JwtOptions> isteyen her yer bunu alır.
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<IJwtService, JwtService>();


        // Token'daki damga özeti güncel mi (her istek ve her hub çağrısı). Güncel özet kişi başına 1 dakika bellekte.
        services.AddMemoryCache();
        services.AddScoped<ISessionStampValidator, SessionStampValidator>();

        // ---------- JWT DOĞRULAMA ----------
        // Gelen her istekteki token'ı nasıl kontrol edeceğimizi söylüyoruz.
        // Ayarları Secrets.json'dan okuyoruz; yoksa uygulama açılırken net bir hata ver.
        JwtOptions jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("Secrets.json'da 'JwtOptions' bulunamadı.");

        // AddAuthentication: "bu uygulamada kimlik doğrulama JWT ile yapılır" (varsayılan yöntem Bearer).
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Token'daki bilgi adlarını (claim tiplerini) OLDUĞU GİBİ kullan, kendi kafana göre çevirme.
                // JwtService token'ı ClaimTypes.NameIdentifier, ClaimTypes.Role gibi adlarla yazıyor;
                // CurrentUserService de aynı adlarla okuyor. Bu ayar kapalı olmazsa .NET bazı adları dönüştürebilir
                // ve CurrentUserService bilgiyi bulamayabilir.
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    // 1) Token'ı BİZ mi ürettik? (Issuer = "atria-api")
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,

                    // 2) Token BİZİM uygulamamız için mi? (Audience = "atria-client")
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,

                    // 3) İmza doğru mu? Gizli anahtarla yeniden hesapla; tek harf değişmişse tutmaz → 401.
                    //    JwtService'te imzalarken kullandığımız anahtarın AYNISI.
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),

                    // 4) Süresi dolmuş mu?
                    ValidateLifetime = true,
                    // Varsayılan olarak .NET süre dolduktan sonra 5 dakika daha tolerans tanır.
                    // Sıfır yapıyoruz: 60 dakika dediysek tam 60 dakika.
                    ClockSkew = TimeSpan.Zero,

                    // Hangi claim "ad", hangisi "rol"? IsInRole() ve RequireRole() rolleri buradan okur.
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };


                // SignalR: tarayıcı WebSocket açarken Authorization başlığı gönderemez; token adreste gelir:
                //   /hubs/office?access_token=eyJ...
                // Sadece /hubs ile başlayan adreslerde token'ı adresten oku. Normal API istekleri yine başlıktan okunur.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        string? accessToken = context.Request.Query["access_token"];
                        PathString path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };

            });


        // ---------- DOSYA DEPOLAMA ----------
        // Ayarları IOptions<...> olarak kullanılabilir yap.
        services.Configure<AwsS3Options>(configuration.GetSection(AwsS3Options.SectionName));
        services.Configure<AzureBlobStorageOptions>(configuration.GetSection(AzureBlobStorageOptions.SectionName));

        // AWS S3 istemcisi. SINGLETON: AWS'nin önerisi; istemci kendi içinde bağlantıları yönetir ve güvenle paylaşılır.
        // Her istekte yeni istemci oluşturmak gereksiz yere bağlantı açıp kapatır.
        AwsS3Options awsOptions = configuration.GetSection(AwsS3Options.SectionName).Get<AwsS3Options>()
            ?? throw new InvalidOperationException("Secrets.json'da 'AwsS3' bulunamadı.");

        services.AddSingleton<IAmazonS3>(new AmazonS3Client(
            new BasicAWSCredentials(awsOptions.AccessKeyId, awsOptions.SecretAccessKey),
            RegionEndpoint.GetBySystemName(awsOptions.Region)));

        // Azure Blob istemcisi. Aynı sebeple Singleton.
        AzureBlobStorageOptions azureOptions = configuration.GetSection(AzureBlobStorageOptions.SectionName).Get<AzureBlobStorageOptions>()
            ?? throw new InvalidOperationException("Secrets.json'da 'AzureBlobStorage' bulunamadı.");

        services.AddSingleton(new BlobServiceClient(azureOptions.ConnectionString));

        // Bizim servislerimiz
        services.AddScoped<IDocumentStorage, S3DocumentStorage>();
        services.AddScoped<IImageStorage, AzureImageStorage>();

        // ---------- E-POSTA ----------
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddScoped<IEmailService, SmtpEmailService>();

        // ---------- DIŞA AKTARMA ----------
        // Singleton: durum tutmuyor, her çağrıda yeni dosya üretiyor; tek nesne yeterli
        services.AddSingleton<IPeopleExcelExporter, PeopleExcelExporter>();


        // ---------- CANLI DURUM ----------
        // Singleton: bağlantı bilgisi uygulama çalıştığı sürece tek yerde tutulmalı
        services.AddSingleton<IPresenceStore, InMemoryPresenceStore>();
        services.Configure<PresenceOptions>(configuration.GetSection(PresenceOptions.SectionName));

        // ---------- MESAJ ŞİFRELEME ----------
        services.Configure<MessageEncryptionOptions>(configuration.GetSection(MessageEncryptionOptions.SectionName));
        services.AddSingleton<IMessageEncryptor, AesGcmMessageEncryptor>();   // Anahtarlar bir kez okunur

        services.AddScoped<IChatAttachmentStorage, S3ChatAttachmentStorage>();

        // ---------- ARKA PLAN İŞLERİ: HANGFIRE ----------
        // İşler (e-postalar, gece işleri, gecikmeli işler) uygulamanın kendi PostgreSQL veritabanında,
        // ayrı "hangfire" şemasında tutulur. Bizim tablolarımıza karışmaz; şemayı Hangfire ilk açılışta kendisi kurar.
        string connectionString = configuration.GetConnectionString("PostgreSql")
            ?? throw new InvalidOperationException("Bağlantı cümlesi 'PostgreSql' bulunamadı.");

        services.AddHangfire(config => config
            // Hangfire 1.8'in veri biçimi (yeni kurulum: en güncel biçimle başlıyoruz)
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            // İş kaydına tip adları kısa yazılır ("ATRIA.Application" sürüm numarası olmadan);
            // projeyi yeniden derleyince eski kuyruktaki işler yine okunabilir.
            .UseSimpleAssemblyNameTypeSerializer()
                       .UseRecommendedSerializerSettings()
            // Biten işler 24 saat yerine 1 saat sonra silinir (temizlik adımı, 19 Aralık 2026)
            .UseFilter(new SucceededJobExpirationFilter())
            .UsePostgreSqlStorage(
                options => options.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions { SchemaName = "hangfire" }));

        // İşçi: uygulamanın içinde arka planda çalışır, kuyruktaki işleri alıp yürütür.
        // Yük testi modunda işçi yok: sahte 5.000 kişi için gece işleri çalışmasın, e-posta kuyruğu işlenmesin.
        if (!configuration.GetValue<bool>(LoadTestMode.EnabledKey))
        {
            services.AddHangfireServer();
        }

        // Handler'ların kullandığı kuyruk. Scoped: IBackgroundJobClient'ı kullanır, durum tutmaz.
        services.AddScoped<IEmailQueue, HangfireEmailQueue>();


        // Arka plan işlerinin şirket kapsamı. Aynı kapsamda TEK nesne: işin Enter(...) ile yazdığını
        // CurrentUserService okur. Bu yüzden ikinci kayıt yeni nesne üretmez, ilkini verir.
        services.AddScoped<BackgroundCompanyScope>();
        services.AddScoped<IBackgroundCompanyScope>(provider => provider.GetRequiredService<BackgroundCompanyScope>());


        // ---------- TOPLANTI: LIVEKIT ----------
        // Bilgisayardaki LiveKit (Docker) ya da LiveKit Cloud: LiveKit:UseCloud seçer (LiveKitServiceRegistration).
        services.AddLiveKit(configuration);

        // ---------- REDIS (birden çok API'nin ortak belleği) ----------
        services.AddRedis(configuration);

        // ---------- SİSTEM DURUMU (Yönetim paneli Y1) ----------
        services.AddSystemHealth(configuration);

        services.AddScoped<IMeetingJobScheduler, HangfireMeetingJobScheduler>();   // Toplantının gecikmeli işleri (yönetici 60 sn)

        services.AddScoped<IMeetingNotesScheduler, HangfireMeetingNotesScheduler>();   // Not alma: 2 saat sorusu, yapay zekâ kapanınca durdurma


        services.AddSingleton<IMeetingHistoryExcelExporter, MeetingHistoryExcelExporter>();   // Toplantı tablosu (Görevler + Toplantılar)

        // Tutanak PDF'i (QuestPDF). Lisans: Community, yıllık brüt geliri 1 milyon USD altındaki şirketlere ücretsiz.
        // Sınır aşılırsa 90 gün geçiş süresi var; sonra ücretli lisans ya da başka kütüphane (proje notu, 14 Aralık 2026).
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        services.AddSingleton<IMeetingMinutesPdfRenderer, MeetingMinutesPdfRenderer>();

        services.AddScoped<ICallJobScheduler, HangfireCallJobScheduler>();   // Aramanın 45 saniye yedek kontrolü

        services.AddScoped<IAccountJobScheduler, HangfireAccountJobScheduler>();   // Müdürün bekleyen numarası (24 saat)

        services.AddScoped<ISupportJobScheduler, HangfireSupportJobScheduler>();   // Giriş yapamayana destek cevabının e-postası (D2)

        services.AddSingleton<IPersonalReportPdfRenderer, PersonalReportPdfRenderer>();   // Raporum PDF'i

        services.AddSingleton<ICompanyReportPdfRenderer, CompanyReportPdfRenderer>();     // Şirket raporu PDF'i
        services.AddSingleton<ICompanyReportExcelExporter, CompanyReportExcelExporter>(); // Şirket raporu Excel'i (kişi bazında)

        services.AddSingleton<ILeaveLedgerPdfRenderer, LeaveLedgerPdfRenderer>();         // Yıllık izin defteri PDF'i
        services.AddSingleton<ILeaveLedgerExcelExporter, LeaveLedgerExcelExporter>();     // Yıllık izin defteri Excel'i

        services.AddSingleton<IAuditLogExcelExporter, AuditLogExcelExporter>();           // İşlem kaydı Excel'i
        services.AddSingleton<IAiCostExcelExporter, AiCostExcelExporter>();               // Yapay zekâ masrafları Excel'i

        return services;
    }
}