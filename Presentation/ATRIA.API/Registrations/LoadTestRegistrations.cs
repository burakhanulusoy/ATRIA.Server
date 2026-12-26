using ATRIA.Application.Constants;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ATRIA.API.Registrations;

// SADECE GELİŞTİRME: Visual Studio'daki "yuk-testi" profili. Aynı PostgreSQL'de ayrı bir veritabanı (AtriaLoadTest) kullanılır;
// normal profile dönünce API yine kendi veritabanına bağlanır.
public static class LoadTestRegistrations
{
    // Servislerden ÖNCE çağrılır: hepsi bağlantı cümlesini buradan geçmiş hâliyle okur.
    public static void AddLoadTestMode(this WebApplicationBuilder builder)
    {
        if (!builder.Configuration.GetValue<bool>(LoadTestMode.EnabledKey))
        {
            return;
        }

        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("Yük testi modu sadece geliştirmede açılabilir.");
        }

        string connectionString = builder.Configuration.GetConnectionString("PostgreSql")
            ?? throw new InvalidOperationException("Bağlantı cümlesi 'PostgreSql' bulunamadı.");

        // Sunucu, kullanıcı ve şifre aynı kalır, sadece veritabanının adı değişir
        var loadTestConnection = new NpgsqlConnectionStringBuilder(connectionString) { Database = LoadTestMode.DatabaseName };

        // En son eklenen ayar kaynağı öncekileri ezer. Bellekte durduğu için, API çalışırken Secrets.json değişse bile
        // bağlantı yanlışlıkla asıl veritabanına dönmez.
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:PostgreSql"] = loadTestConnection.ConnectionString,
            ["EmailOptions:SendingDisabled"] = "true",
            ["Sms:Provider"] = "Log",
            ["Ai:Provider"] = "Fake",
            ["Redis:Endpoint"] = ""   // Asıl veritabanıyla çalışan API'nin sinyalleriyle karışmasın
        });
    }

    // Başlangıç verisinden ÖNCE çağrılır: veritabanı yoksa oluşturur, eksik migration'ları uygular.
    public static async Task PrepareLoadTestDatabaseAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>(LoadTestMode.EnabledKey))
        {
            return;
        }

        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));   // Dolu veritabanında indeks eklemek uzun sürebilir
        await context.Database.MigrateAsync();

        app.Logger.LogWarning("YÜK TESTİ MODU: veritabanı {Database}. E-posta, SMS ve zamanlanmış işler kapalı.", LoadTestMode.DatabaseName);
    }
}