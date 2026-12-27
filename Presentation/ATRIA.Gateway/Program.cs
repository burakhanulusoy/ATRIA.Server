using Microsoft.AspNetCore.HttpOverrides;

// Atria'nın tek kapısı (YARP): tarayıcı ve ngrok sadece bu adresi bilir, istekler arkadaki API'lere dağılır.
// İş kuralı, giriş kontrolü ve veritabanı burada YOK, hepsi API'de. Hangi istek nereye gider: appsettings.json > ReverseProxy.
// Kararlar: proje notları, "7. adım kararları (26 Aralık 2026)".
var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);   // Cevapta "Server: Kestrel" yazmasın

// İsteği yapanın gerçek adresi. ngrok aynı bilgisayarda çalıştığı için bağlantı localhost'tan gelir, asıl adres başlıktadır.
// Başlığa sadece bu bilgisayardan gelirse inanılır; birden çok adres yazıyorsa sadece SONUNCUSU (ngrok'un yazdığı) okunur.
// Cloudflare Tunnel kullanılırsa Cloudflare:Enabled açılır: gerçek adres o zaman SADECE CF-Connecting-IP'den okunur.
bool cloudflareEnabled = builder.Configuration.GetValue<bool>("Cloudflare:Enabled");
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;


    // Docker'da çalışırken ngrok'un isteği localhost'tan değil Docker'ın ağından gelir; o adrese de inanılır
    foreach (string network in builder.Configuration.GetSection("TrustedProxies").Get<string[]>() ?? [])
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }

    if (cloudflareEnabled)
    {
        options.ForwardedForHeaderName = "CF-Connecting-IP";
    }
});

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

// Önce gerçek adres, sonra yönlendirme: YARP, API'ye giden X-Forwarded-For'u buradaki adresle YENİDEN yazar.
// Dışarıdan gönderilen sahte adres API'ye ulaşmaz, API yine tek bir aracı görür.
app.UseForwardedHeaders();
app.MapReverseProxy();

app.Run();