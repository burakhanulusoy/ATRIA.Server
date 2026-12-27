using ATRIA.API.BackgroundServices;
using ATRIA.API.ExceptionHandlers;
using ATRIA.API.Hubs;
using ATRIA.API.Middlewares;
using ATRIA.API.Registrations;
using ATRIA.API.Security;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Extensions;
using ATRIA.Infrastructure.Extensions;
using ATRIA.Persistence.Extensions;
using ATRIA.Persistence.Seeds;
using Hangfire;
using Microsoft.AspNetCore.HttpOverrides;
using Scalar.AspNetCore;
using Serilog;
using System.Text.Json.Serialization;

// Uygulama kurulurken çıkan hatalar da kaydedilsin (logs/startup-....log)
Log.Logger = LoggingRegistrations.CreateStartupLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);   // Cevapta "Server: Kestrel" yazmasın

    // Hata kaydı en başta: sonraki kayıtların uyarıları da loga düşsün
    builder.AddLogging();



    // "yuk-testi" profili: ayrı veritabanı. Bağlantı cümlesini okuyan servislerden önce durmalı.
    builder.AddLoadTestMode();



    // ================= SERVİSLER (DI'a kayıt) =================

    // Her katman kendi servislerini kendisi kaydeder. (JWT doğrulama Infrastructure'ın içinde.)
    builder.Services.AddApplicationServices(builder.Configuration);
    builder.Services.AddPersistenceServices(builder.Configuration);
    builder.Services.AddInfrastructureServices(builder.Configuration);
    builder.Services.AddVerificationCodeSender(builder.Configuration, builder.Environment);   // SMS doğrulama kodu (Sms:Provider)
    builder.Services.AddTurnstileVerifier(builder.Configuration, builder.Environment);        // Bot doğrulaması (Turnstile:SecretKey, işlem kaydı 5b)
    builder.Services.AddTwoFactorSettings(builder.Configuration, builder.Environment);        // İki adımlı giriş (TwoFactor:Enabled)
    builder.Services.AddAiProvider(builder.Configuration, builder.Environment);               // Yapay zekâ servisi (Ai:Provider)
    builder.Services.AddSelfHealth();   // Sistem durumu (Y1): API ve SignalR kontrolü, 5 dakikalık görev

    builder.Services.AddRealtime(builder.Configuration);   // Canlı sinyaller (SignalR): Redis açıksa bütün API'lere dağılır

    // JSON'da enum'lar metin olarak okunur ve yazılır: "Annual", "PendingManager".
    // Sayı göndermek de çalışmaya devam eder ("type": 1).
    builder.Services.ConfigureHttpJsonOptions(options =>
    {
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

    // İstek sınırı (429) ve güvenlik olaylarının işlem kaydı (geçersiz token, yetkisiz işlem, istek sınırı).
    builder.Services.AddSecurityAudit();

    // Yetki kuralları (policy'ler + "her şey varsayılan olarak korumalı" kuralı).
    builder.Services.AddAuthorizationPolicies();

    // Hata yakalayıcımız + .NET'in hata altyapısı.
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    // İşlem kaydı ve istek sınırı için isteği yapanın GERÇEK IP adresi. Araya bir proxy girince (Angular'ın geliştirme proxy'si,
    // Cloudflare Tunnel) bağlantı proxy'den gelir; asıl adres bir başlıkta taşınır.
    // Bu başlığa sadece güvendiğimiz proxy'den gelirse inanılır. Varsayılan güvenilen proxy sadece bu bilgisayar (localhost);
    // dışarıdan biri sahte bir başlık gönderse bile IP değişmez.
    // İnternetten gelen istekte gerçek adresi yönlendirici belirler (ATRIA.Gateway; ngrok ya da Cloudflare) ve buraya tek adres yazar.
    // Kararlar: proje notları, "7. adım kararları (26 Aralık 2026)".
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;


        // Yönlendirici bu bilgisayarda değilse (Docker'da ayrı container) onun ağına da inanılır
        foreach (string network in builder.Configuration.GetSection("TrustedProxies").Get<string[]>() ?? [])
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }

    });


    builder.Services.AddSingleton<IMeetingNotifier, MeetingNotifier>();   // Toplantı listesi, davet, bekleme odası sinyalleri
    // API tarifi (OpenAPI). Scalar endpoint listesini buradan gösterir.
    builder.Services.AddOpenApi();

    // ---------- CANLI YAYIN (SignalR notifier'ları) ----------
    // Singleton: içlerinde sadece IHubContext var (o da singleton). Arka plan servisleri de kullanabilsin diye.
    builder.Services.AddSingleton<IOfficeNotifier, OfficeNotifier>();
    builder.Services.AddSingleton<IMessagingNotifier, MessagingNotifier>();
    builder.Services.AddSingleton<ILeaveNotifier, LeaveNotifier>();   // İzin talebi değişti sinyali
    builder.Services.AddSingleton<IWorkTaskNotifier, WorkTaskNotifier>();   // Görev onayı: onay listesi ve onay/iade sonucu
    builder.Services.AddHostedService<AwayDetectionService>();   // Hareketsizleri "Uzakta" yapan arka plan görevi
    builder.Services.AddSingleton<ICallNotifier, CallNotifier>();   // Birebir arama: çalıyor, açıldı, bitti
    builder.Services.AddSingleton<ISessionNotifier, SessionNotifier>();   // Oturumların değişti (şifre değişti, hesap kapandı)
    builder.Services.AddSingleton<ISupportNotifier, SupportNotifier>();   // Destek talebi değişti (şirket tarafı ve uygulama sahibi)
    builder.Services.AddSingleton<IAssistantNotifier, AssistantNotifier>();   // Atria Asistan sohbeti değişti
    builder.Services.AddSingleton<INotificationsNotifier, NotificationsNotifier>();   // Zil: yeni bildirim, sayı
    builder.Services.AddSingleton<HangfireDashboardSessions>();   // Hangfire paneli: uygulama sahibinin bileti ve 30 dakikalık çerezi
    builder.Services.AddHostedService<ActivitySessionService>(); // Raporlar: açılışta ve kapanışta açık aktiflik oturumlarını kapatır


    var app = builder.Build();


    // "--migrate": tabloları günceller ve kapanır, API açılmaz (Docker'da ayrı bir container)
    if (args.Contains(DatabaseMigration.Argument))
    {
        await app.MigrateDatabaseAsync();
        return;
    }

    // ================= BAŞLANGIÇ VERİLERİ =================

    await app.PrepareLoadTestDatabaseAsync();   // Sadece "yuk-testi" profilinde: veritabanını kurar

    // Roller her ortamda, test verisi (ABC Yazılım + kullanıcılar) sadece geliştirmede.
    await DatabaseSeeder.SeedAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());


    // ================= ZAMANLANMIŞ İŞLER (Hangfire) =================
    // Gece 00:00 durum yayını ve 1 Aralık tatil ekleme. Liste: Infrastructure/Extensions/RecurringJobRegistration.cs
    // Yük testi modunda kaydedilmez.
    if (!app.Configuration.GetValue<bool>(LoadTestMode.EnabledKey))
    {
        app.Services.RegisterRecurringJobs();
    }

    // ================= İSTEK HATTI (yukarıdan aşağı çalışır, SIRA ÖNEMLİ) =================


    // 0) Proxy başlıklarını en başta işle: bundan sonraki her adım (hata yakalayıcı, işlem kaydı) gerçek IP'yi görsün.
    app.UseForwardedHeaders();

    app.UseMiddleware<SecurityHeadersMiddleware>();   // Tarayıcının güvenlik başlıkları, hata cevaplarında da

    // 0b) İstek kodu, sonra istek satırı. İkisi de hata yakalayıcıdan ÖNCE durur: istek satırı 500'ü görür,
    //     hata satırı ve kullanıcının gördüğü mesaj aynı kodu taşır.
    app.UseMiddleware<RequestCodeMiddleware>();
    app.UseRequestLogging();

    // 1) Hata yakalayıcı: sonraki adımların hatalarını yakalar.
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.UseStaticFiles();
        // 2) API tarifi ve Scalar sadece geliştirmede. AllowAnonymous: varsayılan kural her şeyi kapattığı için
        //    bu sayfaları açabilmek adına bilerek açıyoruz.
        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference().AllowAnonymous();

    }

    // Hangfire paneli: https://localhost:7018/hangfire. Kuyruktaki, başarılı, başarısız ve tekrar denenecek işler burada görünür.
    // AllowAnonymous: bizim JWT kuralımızdan muaf (panel tarayıcıda açılır, token başlığı yok). Kapıyı filtre tutar:
    // uygulama sahibinin 30 dakikalık panel çerezi (POST /api/admin/hangfire-session → /hangfire-login); geliştirmede ayrıca
    // bu bilgisayardan gelen istekler (çerezli girişi geliştirmede denemek için appsettings'e "Hangfire:AllowLocalRequests": false).
    // Kararlar: proje notları, "Temizlik adımı kararları (19 Aralık 2026)".
    bool allowLocalDashboard = app.Environment.IsDevelopment() && app.Configuration.GetValue("Hangfire:AllowLocalRequests", true);
    app.MapHangfireDashboard(HangfireDashboardSessions.DashboardPath, new DashboardOptions
    {
        Authorization = [new HangfireDashboardAuthorizationFilter(allowLocalDashboard)],
        DisplayStorageConnectionString = false
    }).AllowAnonymous();

    // 3) http → https. Geliştirmede KAPALI: LiveKit (Docker) webhook'ları HTTP portuna (5125) gönderiyor;
    //    yönlendirme olsaydı istek https'e gidip sertifika hatasına düşerdi. Canlıda her şey https olacak.
    if (!app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    // 4) KİMLİK DOĞRULAMA: "Sen kimsin?" Token'ı okur, doğrular, HttpContext.User'ı doldurur.
    app.UseAuthentication();


    // 4b) İSTEK SINIRI: kimlik belli olduktan sonra (genel sınır kişi başına sayılır), endpoint çalışmadan önce.
    app.UseRateLimiter();

    // 4c) 403 KAYDI: yetkiden ÖNCE durur ki hem yetki kuralının hem handler'ın döndüğü 403'ü görsün.
    app.UseMiddleware<ForbiddenAuditMiddleware>();

    // 5) YETKİ: "Buna iznin var mı?" Endpoint'in kuralına bakar; uymuyorsa 401/403 döner, endpoint hiç çalışmaz.
    //    Sıra önemli: önce kim olduğunu bilmeliyiz, sonra yetkisine bakabiliriz.
    app.UseAuthorization();

    // 6) Endpoint'ler
    app.MapAllEndpoints();

    app.MapHub<AppHub>("/hubs/app");   // Atria'nın canlı santrali
    app.MapHub<OwnerHub>("/hubs/owner", options => options.CloseOnAuthenticationExpiration = true);   // Uygulama sahibinin bağlantısı (D2)
    app.MapSelfHealth();               // GET /health/live: uygulama ayakta mı?


    app.Run();
}
catch (Exception exception) when (exception is not HostAbortedException)   // HostAborted: Add-Migration uygulamayı bilerek yarıda keser
{
    Log.Fatal(exception, "Uygulama açılamadı ya da beklenmedik biçimde durdu.");
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();   // Bellekte bekleyen son satırlar da yazılsın
}