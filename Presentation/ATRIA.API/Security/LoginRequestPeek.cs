using System.Text.Json;

namespace ATRIA.API.Security;

// İstek sınırına takılan giriş denemesinin şirket kodu (işlem kaydı 5). Kayıt o şirkete yazılsın diye
// sadece POST /api/auth/login gövdesinin ilk 4 KB'ı okunur; şifre ya da başka alan hiçbir yere yazılmaz.
// Gövde okunamazsa, JSON değilse ya da kod yoksa null: kayıt eskisi gibi şirketsiz yazılır.
public static class LoginRequestPeek
{
    private const int MaxBodyBytes = 4096;
    private const string LoginPath = "/api/auth/login";
    private const string CompanyCodeField = "companyCode";

    public static async Task<string?> TryReadCompanyCodeAsync(HttpContext httpContext, CancellationToken cancellationToken)
    {
        HttpRequest request = httpContext.Request;
        if (!HttpMethods.IsPost(request.Method) || !request.Path.Equals(LoginPath, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (request.ContentLength is > MaxBodyBytes)
        {
            return null;
        }

        try
        {
            // İstek reddedildiği için endpoint gövdeyi hiç okumayacak; doğrudan okumak güvenli
            byte[] buffer = new byte[MaxBodyBytes];
            int total = 0;
            int read;
            while (total < MaxBodyBytes
                   && (read = await request.Body.ReadAsync(buffer.AsMemory(total, MaxBodyBytes - total), cancellationToken)) > 0)
            {
                total += read;
            }

            using JsonDocument document = JsonDocument.Parse(buffer.AsMemory(0, total));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, CompanyCodeField, StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.String)
                {
                    // Giriş handler'ıyla aynı biçim: boşluksuz, büyük harf ("ABC-4821")
                    string? code = property.Value.GetString()?.Trim().ToUpperInvariant();
                    return string.IsNullOrEmpty(code) ? null : code;
                }
            }
        }
        catch (JsonException)
        {
            // Bozuk gövde: şirketsiz yazılır
        }
        catch (IOException)
        {
            // Bağlantı kesildi: şirketsiz yazılır
        }

        return null;
    }
}