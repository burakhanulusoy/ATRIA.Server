namespace ATRIA.API.Extensions;

public static class RequestBodyExtensions
{
    // Gövdeyi sadece BELLEĞE okur. IFormFile kullanılmaz: büyük dosyayı geçici olarak diske yazar.
    // Boyutu belirsiz ya da maxBytes'tan büyükse boş döner.
    public static async Task<byte[]> ReadBytesAsync(this HttpRequest request, int maxBytes, CancellationToken cancellationToken)
    {
        if (request.ContentLength is not long length || length > maxBytes)
        {
            return [];
        }

        using var buffer = new MemoryStream((int)length);
        await request.Body.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }
}