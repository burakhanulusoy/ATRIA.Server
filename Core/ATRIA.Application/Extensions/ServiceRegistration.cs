using ATRIA.Application.Behaviors;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.Messaging.Helpers;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;




namespace ATRIA.Application.Extensions;

// Application katmanının servislerini DI'a kaydeder. Program.cs'ten tek satırla çağrılır.
public static class ServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Bu projenin (Application) derlenmiş hali. MediatR, AutoMapper ve FluentValidation
        // handler'ları, profilleri ve validator'ları bunun içinde arayıp bulacak.
        var assembly = typeof(ServiceRegistration).Assembly;

        // ---------- MEDIATR ----------
        services.AddMediatR(cfg =>
        {
            // Lisans anahtarı Secrets.json'dan okunuyor. Yoksa MediatR yine çalışır ama loga uyarı yazar.
            cfg.LicenseKey = configuration["LuckyPenny:MediatRLicenseKey"];

            // Application içindeki bütün handler'ları bul ve kaydet. Yeni handler eklediğinde buraya dokunmazsın.
            cfg.RegisterServicesFromAssembly(assembly);

            // Behavior'lar. SIRA ÖNEMLİ: ilk eklenen en dışta çalışır (soğanın dış katmanı).
            // Logging dışta: validasyon hatası da dahil her isteğin süresini ve sonucunu görür.
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        // ---------- AUTOMAPPER ----------
        // Application içindeki bütün Profile sınıflarını bulur (DepartmentProfile gibi).
        services.AddAutoMapper(cfg =>
        {
            cfg.LicenseKey = configuration["LuckyPenny:AutoMapperLicenseKey"];
        }, assembly);

        // ---------- FLUENTVALIDATION ----------
        // Application içindeki bütün validator'ları bulur ve kaydeder.
        services.AddValidatorsFromAssembly(assembly);
        // Mesaj sonucu üreticisi (şifre çözme + tepkiler + dosyalar). Birden fazla handler kullanıyor.
        services.AddScoped<MessageResultBuilder>();


        // İzin bakiyesi hesabı. Talep oluşturma, bakiye ekranı ve İK ekranı kullanıyor.
        services.AddScoped<LeaveBalanceService>();

        // (YENİ) İzin onay akışının ortak parçaları. Scoped: içlerinde UserManager ve repository var (istek başına).
        services.AddScoped<LeaveApproverResolver>();      // "Talep kimin onayında?" kuralı (yetki + bildirim)
        services.AddScoped<LeaveHistoryFactory>();        // Geçmiş satırı (işlemi yapanın o anki adı ve rolüyle)
        services.AddScoped<LeaveNotificationService>();   // Kime hangi e-posta, kime canlı sinyal


        services.AddScoped<LeaveEntitlementService>();    // (YENİ) Yıllık hak değişikliği (gerekçe, kayıt)

        return services;
    }
}