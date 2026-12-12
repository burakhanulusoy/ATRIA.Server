namespace ATRIA.Application.Helpers;

// Dosyanın İÇERİĞİNE bakarak türünü doğrular (dosya imzası / "magic number").
// Tarayıcının gönderdiği tür (Content-Type) sadece bir beyandır; ilk baytlar gerçeği söyler.
public static class FileSignatures
{
    private const int HeaderSize = 16;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];   // ‰PNG....
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Pdf = [0x25, 0x50, 0x44, 0x46, 0x2D];                       // %PDF-
    private static readonly byte[] Gif = [0x47, 0x49, 0x46, 0x38];                             // GIF8
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04];                             // PK.. (Office dosyaları da ZIP'tir)
    private static readonly byte[] Riff = [0x52, 0x49, 0x46, 0x46];                            // RIFF
    private static readonly byte[] Webp = [0x57, 0x45, 0x42, 0x50];                            // WEBP (8. bayttan itibaren)

    // Akıştan okuyup kontrol eder; okuduktan sonra akışı başa sarar (yükleme baştan yapılabilsin).
    public static async Task<bool> MatchesContentTypeAsync(Stream stream, string contentType, CancellationToken cancellationToken)
    {
        if (!stream.CanSeek)
        {
            return false;
        }

        byte[] header = new byte[HeaderSize];
        stream.Position = 0;
        int readCount = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        stream.Position = 0;

        return Matches(header.AsSpan(0, readCount), contentType);
    }

    // İlk baytlar (en az 16 önerilir) beyan edilen türle uyuşuyor mu?
    // ReadOnlySpan: dizinin bir bölümüne kopyalamadan bakmak.
    public static bool Matches(ReadOnlySpan<byte> header, string contentType)
    {
        if (contentType == "image/png")
        {
            return header.StartsWith(Png);
        }

        if (contentType == "image/jpeg")
        {
            return header.StartsWith(Jpeg);
        }

        if (contentType == "application/pdf")
        {
            return header.StartsWith(Pdf);
        }

        if (contentType == "image/gif")
        {
            return header.StartsWith(Gif);
        }

        if (contentType == "image/webp")
        {
            // WEBP: "RIFF" + 4 bayt boyut + "WEBP"
            return header.Length >= 12 && header.StartsWith(Riff) && header.Slice(8, 4).SequenceEqual(Webp);
        }

        if (contentType == "application/zip" || contentType.StartsWith("application/vnd.openxmlformats-officedocument."))
        {
            return header.StartsWith(Zip);
        }

        return false;
    }
}