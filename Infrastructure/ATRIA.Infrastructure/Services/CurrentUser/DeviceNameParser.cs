namespace ATRIA.Infrastructure.Services.CurrentUser;

// User-agent metnini kısa bir cihaz adına çevirir: "Chrome · Windows", "Safari · iOS", "Postman", "Betik (curl)".
// Paket kullanmıyoruz: işlem kaydına bu kadarı yetiyor ve ham user-agent hiç saklanmıyor (KVKK, en az veri).
// SIRA ÖNEMLİ: Edge'in metninde "Chrome" da geçer, Chrome'unkinde "Safari" de; özelden genele doğru bakıyoruz.
public static class DeviceNameParser
{
    private const int MaxLength = 64;   // Tablodaki Device sütununun uzunluğu

    // Tarayıcı olmayan istemciler. Betik görmek güvenlik açısından önemli (tasarımdaki "Betik (python-requests)").
    private static readonly (string Marker, string Name)[] Tools =
    [
        ("PostmanRuntime", "Postman"),
        ("curl/", "Betik (curl)"),
        ("Wget", "Betik (wget)"),
        ("python-requests", "Betik (python-requests)"),
        ("python-httpx", "Betik (python-httpx)"),
        ("aiohttp", "Betik (aiohttp)"),
        ("Go-http-client", "Betik (Go)"),
        ("okhttp", "Betik (okhttp)"),
        ("node-fetch", "Betik (node-fetch)"),
        ("axios", "Betik (axios)"),
        ("Java/", "Betik (Java)")
    ];

    private static readonly (string Marker, string Name)[] Browsers =
    [
        ("Edg", "Edge"),                       // "Edg/120", "EdgA/", "EdgiOS/"
        ("OPR/", "Opera"),
        ("SamsungBrowser", "Samsung Internet"),
        ("Firefox/", "Firefox"),
        ("FxiOS", "Firefox"),
        ("CriOS", "Chrome"),                   // iPhone'daki Chrome
        ("Chrome/", "Chrome"),
        ("Safari/", "Safari")
    ];

    private static readonly (string Marker, string Name)[] Systems =
    [
        ("Windows", "Windows"),
        ("iPhone", "iOS"),
        ("iPad", "iPadOS"),
        ("Android", "Android"),                // Android'in metninde "Linux" da geçer; önce bakılıyor
        ("CrOS", "ChromeOS"),
        ("Mac OS X", "macOS"),
        ("Macintosh", "macOS"),
        ("Linux", "Linux")
    ];

    public static string? Parse(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        string? tool = FindFirst(userAgent, Tools);
        if (tool != null)
        {
            return tool;
        }

        string browser = FindFirst(userAgent, Browsers) ?? "Bilinmeyen tarayıcı";
        string? system = FindFirst(userAgent, Systems);

        string text = system == null ? browser : $"{browser} · {system}";
        return text.Length <= MaxLength ? text : text[..MaxLength];
    }

    private static string? FindFirst(string userAgent, (string Marker, string Name)[] candidates)
    {
        foreach ((string marker, string name) in candidates)
        {
            if (userAgent.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return null;
    }
}