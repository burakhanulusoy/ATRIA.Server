using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using System.Text;

namespace ATRIA.API.Endpoints.Dev;

// ============================== GEÇİCİ ==============================
// S3 ve Azure bağlantısını denemek için. SADECE Development'ta eşleniyor (Program.cs).
// Belge yükleme adımında bu dosya ve Program.cs'teki satırı SİLİNECEK.
// ====================================================================
public static class DevEndpoints
{
    public static void MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        var dev = app.MapGroup("/api/dev").WithTags("Dev").AllowAnonymous();

        // GET /api/dev/storage-check
        // Üç yere küçük bir metin dosyası yükler ve açma linklerini döner.
        dev.MapGet("/storage-check", async (IDocumentStorage documentStorage, IImageStorage imageStorage, CancellationToken cancellationToken) =>
        {
            string fileName = $"test-{Guid.NewGuid()}.txt";
            byte[] content = Encoding.UTF8.GetBytes($"Atria depolama testi. Yüklenme zamanı (UTC): {DateTime.UtcNow:O}");

            // 1) S3 (kapalı) → 5 dakikalık imzalı link
            string s3Key = $"dev-tests/{fileName}";
            using (var stream = new MemoryStream(content))
            {
                await documentStorage.UploadAsync(s3Key, stream, "text/plain; charset=utf-8", cancellationToken);
            }
            string s3SignedUrl = await documentStorage.GetDownloadUrlAsync(s3Key, "atria-test-özlük.txt", FileLimits.DocumentLinkLifetime);

            // 2) Azure profile-photos (kapalı) → imzalı link
            string photoBlobName = $"dev-tests/{fileName}";
            using (var stream = new MemoryStream(content))
            {
                await imageStorage.UploadProfilePhotoAsync(photoBlobName, stream, "text/plain; charset=utf-8", cancellationToken);
            }
            string photoSignedUrl = imageStorage.GetProfilePhotoUrl(photoBlobName, TimeSpan.FromMinutes(5));

            // 3) Azure company-logos (herkese açık) → düz adres
            string logoUrl;
            using (var stream = new MemoryStream(content))
            {
                logoUrl = await imageStorage.UploadCompanyLogoAsync($"dev-tests/{fileName}", stream, "text/plain; charset=utf-8", cancellationToken);
            }

            return Results.Ok(new
            {
                s3SignedUrl,                                          // açılmalı
                s3UrlWithoutSignature = s3SignedUrl.Split('?')[0],    // açılMAMALI (kapalı bucket)
                photoSignedUrl,                                       // açılmalı
                photoUrlWithoutSignature = photoSignedUrl.Split('?')[0], // açılMAMALI (kapalı container)
                logoUrl                                               // açılmalı (herkese açık)
            });
        });

        // POST /api/dev/email-check?to=adresin@gmail.com
        // Örnek verilerle "Atria hesabınız hazır" e-postasını verilen adrese gönderir.
        dev.MapPost("/email-check", async (string to, IEmailService emailService, CancellationToken cancellationToken) =>
        {
            var testEmail = new AccountCreatedEmail(
                ToEmail: to,
                FullName: "Oğuz Nalbant",
                CompanyName: "Nova Muhasebe",
                CompanyCode: "NOV-8862",
                LoginName: "oguz.nalbant",
                TemporaryPassword: "Kt7mPq2xNa4w");

            await emailService.SendAccountCreatedAsync(testEmail, cancellationToken);
            return Results.Ok(new { message = $"Test e-postası gönderildi: {to}" });
        });


    }
}