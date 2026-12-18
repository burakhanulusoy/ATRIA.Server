using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Helpers;
using ATRIA.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ATRIA.Infrastructure.Services.Sms;

// TurkeySMS OTP hizmeti: kodu TurkeySMS üretir, SMS'i gönderir ve yanıtta otp_code olarak bize döndürür.
// Mesaj sabit şablon (gönderen OTPSMS): "482913 / Aktivasyon kodunuz OTP / Atria".
//
// Tipli HttpClient: adres ve zaman aşımı SmsServiceRegistration'da ayarlanır.
// Tekrar deneme YOK: ikinci istek ikinci bir SMS ve farklı bir kod demek olabilir; kullanıcı "Yeniden gönder"e basar.
// API anahtarı ve kod asla log'a yazılmaz.
// Kararlar: proje notları, "Profilim P2 kararları (18 Aralık 2026)".
public partial class TurkeySmsCodeSender(
    HttpClient httpClient,
    IOptions<SmsOptions> smsOptions,
    ILogger<TurkeySmsCodeSender> logger) : IVerificationCodeSender
{
    private const string SendPath = "/otp/send";
    private const int TurkishLanguage = 1;
    private const int CodeLength = 6;
    private const int MaxLoggedBodyLength = 500;

    public async Task<VerificationCodeSendResult> SendAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        string maskedPhone = ContactMask.Phone(phoneNumber);

        var request = new
        {
            api_key = smsOptions.Value.TurkeySms.ApiKey,
            mobile = ToProviderFormat(phoneNumber),
            lang = TurkishLanguage,
            digits = CodeLength
        };

        HttpResponseMessage response;
        string body;
        try
        {
            response = await httpClient.PostAsJsonAsync(SendPath, request, cancellationToken);
            body = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // İstek iptal edilmediyse bu, HttpClient'ın zaman aşımıdır
            logger.LogWarning("TurkeySMS zaman aşımı ({Phone}).", maskedPhone);
            return VerificationCodeSendResult.Failure("SMS sağlayıcısı zamanında cevap vermedi.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "TurkeySMS'e ulaşılamadı ({Phone}).", maskedPhone);
            return VerificationCodeSendResult.Failure("SMS sağlayıcısına ulaşılamadı.");
        }

        using (response)
        {
            string? code = ReadOtpCode(body);
            if (response.IsSuccessStatusCode && code is not null)
            {
                logger.LogInformation("TurkeySMS doğrulama kodu gönderdi ({Phone}).", maskedPhone);
                return VerificationCodeSendResult.Success(code);
            }

            // Belgelerde yanıt biçimi tam değil: kodu bulamadıysak yanıtı rakamları gizleyerek log'a yazarız.
            string? errorCode = ErrorCodePattern().Match(body) is { Success: true } match ? match.Value : null;
            logger.LogWarning("TurkeySMS kodu göndermedi ({Phone}). HTTP {Status}, hata kodu {ErrorCode}, yanıt: {Body}",
                maskedPhone, (int)response.StatusCode, errorCode ?? "yok", HideDigits(body));

            return VerificationCodeSendResult.Failure(errorCode is null
                ? "SMS sağlayıcısı kodu göndermedi."
                : $"SMS sağlayıcısı kodu göndermedi ({errorCode}).");
        }
    }

    // +905321234567 → 905321234567
    private static string ToProviderFormat(string phoneNumber)
    {
        return new string(phoneNumber.Where(char.IsDigit).ToArray());
    }

    // Yanıtın neresinde olursa olsun "otp_code" alanını arar (sayı ya da metin olabilir). Geçerli kod değilse null.
    private static string? ReadOtpCode(string body)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            string? code = FindOtpCode(document.RootElement);
            return code is not null && CodePattern().IsMatch(code) ? code : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FindOtpCode(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, "otp_code", StringComparison.OrdinalIgnoreCase))
                {
                    return property.Value.ValueKind switch
                    {
                        JsonValueKind.String => property.Value.GetString(),
                        JsonValueKind.Number => property.Value.GetRawText(),
                        _ => null
                    };
                }

                string? nested = FindOtpCode(property.Value);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                string? nested = FindOtpCode(item);
                if (nested is not null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    // Log'a giden yanıtta 4 ve daha uzun rakam dizileri (kod, telefon) gizlenir, metin kısaltılır
    private static string HideDigits(string body)
    {
        string hidden = LongDigitsPattern().Replace(body, match => new string('#', match.Length));
        return hidden.Length > MaxLoggedBodyLength ? hidden[..MaxLoggedBodyLength] + "…" : hidden;
    }

    [GeneratedRegex(@"^\d{4,8}$")]
    private static partial Regex CodePattern();

    [GeneratedRegex(@"TS-\d{3,5}")]
    private static partial Regex ErrorCodePattern();

    [GeneratedRegex(@"\d{4,}")]
    private static partial Regex LongDigitsPattern();


}