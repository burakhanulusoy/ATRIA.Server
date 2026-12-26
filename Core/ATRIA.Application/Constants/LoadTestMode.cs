namespace ATRIA.Application.Constants;

// SADECE GELİŞTİRME: yük testi. Visual Studio'da "yuk-testi" profiliyle açılınca API ayrı bir veritabanına bağlanır;
// e-posta ve SMS gitmez, zamanlanmış işler çalışmaz. Kurulumu: API/Registrations/LoadTestRegistrations.cs
// Kararlar: proje notları, "Redis adımı, 2. adım kararları (26 Aralık 2026)".
public static class LoadTestMode
{
    public const string EnabledKey = "LoadTest:Enabled";       // Profil bunu ortam değişkeni olarak verir (LoadTest__Enabled)
    public const string DatabaseName = "AtriaLoadTest";
}