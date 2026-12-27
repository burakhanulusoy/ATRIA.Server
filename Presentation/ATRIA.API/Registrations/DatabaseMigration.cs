using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.API.Registrations;

// "--migrate" ile açılan API sadece tabloları günceller ve kapanır: istek almaz, arka plan işi çalıştırmaz.
// Docker'da ayrı bir container'da bir kez çalışır, API'ler ondan SONRA açılır; ikisi aynı anda tablo kurmaya kalkmaz.
// Visual Studio'da kullanılmaz, orada migration'lar elle uygulanır.
public static class DatabaseMigration
{
    public const string Argument = "--migrate";

    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));   // Dolu veritabanında indeks eklemek uzun sürebilir

        int pendingCount = (await context.Database.GetPendingMigrationsAsync()).Count();
        if (pendingCount == 0)
        {
            app.Logger.LogInformation("Veritabanı güncel, uygulanacak migration yok.");
            return;
        }

        app.Logger.LogInformation("{Count} migration uygulanıyor.", pendingCount);
        await context.Database.MigrateAsync();
        app.Logger.LogInformation("Veritabanı hazır.");
    }
}