using ATRIA.Application.Base;
using System.Net;

namespace ATRIA.IntegrationTests.Setup;

// API'nin cevabı: durum kodu ve gövde. Token'sız istekteki 401 gibi bazı cevapların gövdesi boştur.
public sealed record ApiResponse<T>(HttpStatusCode Status, BaseResult<T>? Body)
{
    // İlk hatanın metni; hata yoksa boş
    public string ErrorMessage
    {
        get { return Body?.Errors.FirstOrDefault()?.ErrorMessage ?? string.Empty; }
    }

    // Başarılı cevabın verisi. İstek beklenmedik biçimde reddedildiyse test sebebini göstererek kalır.
    public T Data
    {
        get
        {
            if (Body is { IsSuccessful: true, Data: not null })
            {
                return Body.Data;
            }

            throw new InvalidOperationException($"İstek başarısız: {(int)Status} {ErrorMessage}");
        }
    }
}