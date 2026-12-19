namespace ATRIA.API.Security;

// Cloudflare'in her isteğe eklediği başlıklar (işlem kaydı 5). Kararlar: proje notları, "Cloudflare kararları (19 Aralık 2026)".
// CF-Connecting-IP: isteği yapanın gerçek IP'si. Cloudflare:Enabled açıkken ForwardedHeaders gerçek IP'yi bundan okur.
// CF-Ray: Cloudflare'in istek numarası. ForwardedHeaders bunu silmez; istek tünelden geldi mi sorusunu o cevaplar.
public static class CloudflareHeaders
{
    public const string SectionName = "Cloudflare";
    public const string ConnectingIp = "CF-Connecting-IP";
    public const string Ray = "CF-Ray";

    // İstek Cloudflare'den (tünelden) mi geldi? Tünel istekleri bağlantı olarak 127.0.0.1'den gelir;
    // böyle bir istek hiçbir zaman "bu bilgisayardan" sayılmamalı (Hangfire panelinin çerezsiz girişi gibi).
    public static bool IsFromCloudflare(HttpContext httpContext)
    {
        return httpContext.Request.Headers.ContainsKey(ConnectingIp) || httpContext.Request.Headers.ContainsKey(Ray);
    }
}