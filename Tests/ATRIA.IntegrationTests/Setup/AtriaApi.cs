using ATRIA.API.BackgroundServices;
using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ATRIA.IntegrationTests.Setup;

// Atria'nın kendisi, testin içinde çalışır: Program.cs, ara katmanlar, yetki kuralları ve veritabanı gerçektir.
// "Testing" ortamında açılır: Secrets.json okunmaz ve canlıdaki sıkı kurallar geçerlidir (iki adımlı giriş, bot doğrulaması açık).
public sealed class AtriaApi(IReadOnlyDictionary<string, string> settings) : WebApplicationFactory<Program>
{
    private const string EnvironmentName = "Testing";

    // SMS'le gidecek kodlar buraya düşer, testler buradan okur
    public FakeCodeSender Codes { get; } = new();

    // Depoya yüklenen belgeler ve yapay zekâya giden istekler
    public FakeDocumentStorage Documents { get; } = new();
    public SpyAiProvider Ai { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);

        // UseSetting: Program.cs daha ilk satırlarında bu ayarları görür (servisler kaydedilirken okunuyorlar)
        foreach ((string key, string value) in settings)
        {
            builder.UseSetting(key, value);
        }

        // Dış dünyaya çıkan servislerin yerine sahteleri. Aynı arayüz için en son kayıt geçerlidir.
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IVerificationCodeSender>(Codes);
            services.AddSingleton<ITurnstileVerifier, FakeTurnstileVerifier>();
            services.AddSingleton<ILiveKitService, FakeLiveKit>();
            services.AddSingleton<IDocumentStorage>(Documents);
            services.AddSingleton<IAiProvider>(Ai);

            RemoveHealthChecks(services);
        });
    }

    // Bir servisi istek atmadan çalıştırır: gece işini hemen başlatmak ya da veritabanına bakmak için. Giriş yapmış kimse yoktur.
    public async Task UseAsync<TService>(Func<TService, Task> action) where TService : notnull
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    // 5 dakikada bir OpenAI, S3 ve LiveKit gibi servislere bakan görev: testte internete çıkılmaz
    private static void RemoveHealthChecks(IServiceCollection services)
    {
        ServiceDescriptor healthService = services.Single(service =>
            service.ServiceType == typeof(IHostedService) && service.ImplementationType == typeof(SystemHealthService));

        services.Remove(healthService);
    }
}