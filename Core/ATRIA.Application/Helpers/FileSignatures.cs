namespace ATRIA.Application.Helpers;

// Dosyanın İÇERİĞİNE bakarak türünü doğrular ("magic number" / dosya imzası).
// Tarayıcının gönderdiği tür (Content-Type) sadece bir beyandır, değiştirilebilir.
// Her dosya biçimi belirli baytlarla başlar; biz o baytlara bakıyoruz.
// Belge adımında PDF için de kullanılacak.
public static class FileSignatures
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];   // ‰PNG....
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Pdf = [0x25, 0x50, 0x44, 0x46, 0x2D];                       // %PDF-

    // Dosyanın ilk baytları beyan edilen türle uyuşuyor mu?
    // Okuduktan sonra akışı (stream) başa sarar; yükleme en baştan yapılabilsin.
    public static async Task<bool> MatchesContentTypeAsync(Stream stream, string contentType, CancellationToken cancellationToken)
    {
        // Başa sarılamayan akış kontrol edilemez (yüklenen form dosyaları başa sarılabilir)
        if (!stream.CanSeek)
        {
            return false;
        }

        byte[] header = new byte[8];
        stream.Position = 0;
        int readCount = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        stream.Position = 0;

        byte[]? expected = GetSignature(contentType);
        if (expected is null || readCount < expected.Length)
        {
            return false;
        }

        // Okunan ilk baytlar beklenen imzayla birebir aynı mı?
        return header.AsSpan(0, expected.Length).SequenceEqual(expected);
    }

    private static byte[]? GetSignature(string contentType)
    {
        if (contentType == "image/png")
        {
            return Png;
        }

        if (contentType == "image/jpeg")
        {
            return Jpeg;
        }

        if (contentType == "application/pdf")
        {
            return Pdf;
        }

        return null;
    }
}