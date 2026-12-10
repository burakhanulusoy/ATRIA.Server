namespace ATRIA.Application.Options;

// Secrets.json'daki "JwtOptions" bölümünün C# karşılığı.
// .NET, JSON'daki alanları adlarına göre bu sınıfa doldurur (Infrastructure'da Configure<JwtOptions> ile bağlıyoruz).
// Application'da duruyor, çünkü ileride Application'daki kodlar da süreyi bilmek isteyebilir (örneğin refresh token).
public class JwtOptions
{
    // Secrets.json'daki bölümün adı. Kodda "JwtOptions" metnini elle yazmamak için.
    public const string SectionName = "JwtOptions";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpireInMinutes { get; set; }

    // YENİ: Refresh token süresi, "Oturumum açık kalsın" SEÇİLİ DEĞİLSE (saat).
    public int RefreshTokenHours { get; set; }

    // YENİ: Refresh token süresi, "Oturumum açık kalsın" SEÇİLİYSE (gün).
    public int RememberMeRefreshTokenDays { get; set; }
}