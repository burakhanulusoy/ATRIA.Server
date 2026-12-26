using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Persistence.Context;
using ATRIA.Persistence.Interceptors;
using ATRIA.Persistence.Repositories;
using ATRIA.Persistence.Security;
using ATRIA.Persistence.Seeds;
using ATRIA.Persistence.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Persistence.Extensions;

// Persistence katmanının servislerini DI'a kaydeder. Program.cs'ten tek satırla çağrılır:
//   builder.Services.AddPersistenceServices(builder.Configuration);
// Böylece Program.cs Persistence'ın içini bilmez; her katman kendi kaydını kendisi yapar.
public static class ServiceRegistration
{
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Interceptor durum (state) tutmuyor; uygulama boyunca tek bir tane yeterli (Singleton).
        services.AddSingleton<AuditInterceptor>();
        services.AddSingleton<SlowQueryInterceptor>();   // Yarım saniyeden uzun süren sorguyu loga yazar

        // (sp, options): sp = servis sağlayıcı. Interceptor'ı "new" ile değil DI'dan alıyoruz;
        // ileride interceptor'a bir servis lazım olursa (örn. işlemi yapan kullanıcı) buraya dokunmadan eklenebilir.
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("PostgreSql"));

            options.AddInterceptors(
                       sp.GetRequiredService<AuditInterceptor>(),
                       sp.GetRequiredService<SlowQueryInterceptor>());

        });

        // ---------- ORTAK ANAHTAR (ASP.NET Data Protection) ----------
        // Hangfire panelinin bileti ve çerezi bununla mühürlenir. Anahtar API'nin bilgisayarında değil veritabanında durur:
        // birden çok API birbirinin mührünü tanır, sunucu ya da Docker yenilenince anahtar kaybolmaz.
        // SetApplicationName: bütün API'lerde aynı olmalı; değişirse eski mühürler geçersiz olur.
        services.AddDataProtection()
            .SetApplicationName("Atria")
            .PersistKeysToDbContext<AppDbContext>();

        // Anahtar tabloya şifreli yazılır (IMessageEncryptor Infrastructure'da kayıtlı)
        services.AddOptions<KeyManagementOptions>()
            .Configure<IMessageEncryptor>((options, encryptor) => options.XmlEncryptor = new DataProtectionKeyEncryptor(encryptor));


        // ---------- REPOSITORY VE UNITOFWORK ----------
        // typeof(IRepository<>): "<>" boş = her tip için. Handler IRepository<Department> isterse
        // DI kendisi GenericRepository<Department> oluşturup verir. Her tablo için ayrı kayıt yazmıyoruz.
        // Scoped: bir HTTP isteği boyunca aynı nesne; böylece repository'ler ve UnitOfWork aynı context'i paylaşır.
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();


        // ---------- IDENTITY ----------
        // AddIdentityCore: Identity'nin ÇEKİRDEĞİ. Kullanıcı yönetimi (UserManager), şifre hash'leme, kilitleme.
        // ZenBlog'daki AddIdentity'den farkı: AddIdentity cookie ile giriş altyapısını da kurar; biz JWT kullandığımız
        // için cookie'ye ihtiyacımız yok. ZenBlog'da "önce Persistence, sonra Infrastructure kaydedilmeli" diye bir
        // sıralama sorunu vardı; sebebi AddIdentity'nin cookie ayarlarıydı. AddIdentityCore ile o sorun hiç yok.
        services.AddIdentityCore<AppUser>(options =>
        {
            // Şifre kuralları ("Yeni şifre belirleme" tasarımındaki kurallar)
            options.Password.RequiredLength = 8;               // En az 8 karakter
            options.Password.RequireUppercase = true;          // Büyük harf
            options.Password.RequireLowercase = true;          // Küçük harf
            options.Password.RequireDigit = true;              // En az bir rakam
            options.Password.RequireNonAlphanumeric = false;   // Özel karakter (!, ? gibi) ZORUNLU DEĞİL (tasarımda yok)
            // "Geçici şifreden farklı" kuralını Identity bilmez; onu şifre değiştirme handler'ında biz kontrol edeceğiz.

            // Kullanıcı
            options.User.RequireUniqueEmail = true;   // Aynı e-posta iki hesapta olamaz
            // UserName'de izin verilen karakterler. Varsayılan listenin sonuna ":" ekledik, çünkü UserName'i
            // "ŞİRKETKODU:kullanıcıadı" olarak tutuyoruz (örn. "ABC-4821:ahmet.yilmaz"). AppUser'da anlatmıştık.
            options.User.AllowedUserNameCharacters =
                "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+:";

            // Kilitleme: 5 hatalı şifreden sonra hesap 15 dakika kilitlenir (kaba kuvvet saldırısına karşı).
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.AllowedForNewUsers = true;
        })
        .AddRoles<AppRole>()                          // Rolleri de kullan (RoleManager<AppRole>)
        .AddEntityFrameworkStores<AppDbContext>();    // Kullanıcı ve rolleri bizim AppDbContext'e (PostgreSQL) kaydet

        services.AddScoped<IUserReadService, UserReadService>();   // Kullanıcı okuma sorguları (şirket açıkça verilir)
        services.AddScoped<IMessagingReadService, MessagingReadService>();
        services.AddScoped<IMessageRetentionStore, MessageRetentionStore>();   // Süresi dolan mesajlar: sayma ve gerçek silme

        services.AddScoped<ILeaveReadService, LeaveReadService>();          // İzin listeleri ve takvim
        services.AddScoped<IWorkTaskReadService, WorkTaskReadService>();    // Görevlerim listesi, takvimi ve sayıları


        services.AddScoped<IMeetingReadService, MeetingReadService>();      // Süren toplantılar ve katılımcılar
        services.AddScoped<IMeetingMessageStore, MeetingMessageStore>();    // Gizli toplantı sohbetinin kalıcı silinmesi
        services.AddScoped<ICallReadService, CallReadService>();            // Birebir aramalar ("Görüşmede" durumu, webhook)

        services.AddScoped<IActivityReadService, ActivityReadService>();    // Aktiflik: açık oturumlar, şirketlerin uzakta süresi


        services.AddScoped<IReportReadService, ReportReadService>();        // Raporların ham veri sorguları (aktiflik, toplantı, görüşme, izin, tatil)
        services.AddScoped<IActivitySummaryStore, ActivitySummaryStore>();  // Gece özeti: günü yaz, işaretle, süresi dolanları sil


        services.AddScoped<IDemoDataService, DemoDataService>();            // SADECE GELİŞTİRME: örnek veri (/api/dev/demo-activity)
        services.AddScoped<LoadTestMessageWriter>();                        // SADECE GELİŞTİRME: yük testi verisi (/api/dev/load-test)
        services.AddScoped<LoadTestActivityWriter>();
        services.AddScoped<ILoadTestDataService, LoadTestDataService>();





        services.AddScoped<IAuditLogStore, AuditLogStore>();                // İşlem kaydı: sadece ekleme ve okuma

        services.AddScoped<IAuditLogReadService, AuditLogReadService>();    // İşlem kaydı ekranı: liste, ayrıntı (kartlar 4b, Excel 4c)


        services.AddScoped<IVerificationCodeStore, VerificationCodeStore>();  // Doğrulama kodları: ekleme, sayım, geçersiz kılma, temizlik

        services.AddScoped<ISecurityTokenStore, SecurityTokenStore>();        // Tek kullanımlık güvenlik biletleri (şifre sıfırlama, P8 bağlantısı)
        services.AddScoped<ITrustedDeviceStore, TrustedDeviceStore>();        // Güvenilen cihazlar (iki adımlı giriş)

        services.AddScoped<IBackupCodeStore, BackupCodeStore>();              // Uygulama sahibinin yedek kodları

        services.AddScoped<ICompanyAdminStore, CompanyAdminStore>();          // Uygulama sahibinin şirketler ekranı ve abonelik gece işi (O2)

        services.AddScoped<ISystemHealthStore, SystemHealthStore>();          // Sistem durumu: kontrol sonuçları ve kesintiler (Y1)

        services.AddScoped<ISecurityMonitoringStore, SecurityMonitoringStore>();   // Güvenlik sayfası: bütün şirketlerin sayıları (Y2)


        services.AddScoped<ISupportTicketStore, SupportTicketStore>();             // Destek talepleri (D1)



        services.AddScoped<IAiUsageStore, AiUsageStore>();                         // Yapay zekâ masrafları: sadece ekleme ve okuma

        services.AddScoped<IMorningSummaryStore, MorningSummaryStore>();           // Sabah özetinin alıcıları ve biten belgeler
        services.AddScoped<IAssistantMessageStore, AssistantMessageStore>();       // Atria Asistan sohbetleri

        services.AddScoped<INotificationStore, NotificationStore>();               // Zildeki bildirimler

        services.AddScoped<IAssistantQuestionCounter, AssistantQuestionCounter>(); // Kişi başı günlük soru sayacı
        services.AddScoped<IAssistantRatingStore, AssistantRatingStore>();         // Cevaplara verilen 👍 ve 👎


        services.AddScoped<IMeetingNoteStore, MeetingNoteStore>();                 // Not alma: gerçek silme, süren not almalar

        services.AddScoped<IMeetingNotePartStore, MeetingNotePartStore>();         // Not alma: konuşma parçaları



        return services;
    }
}