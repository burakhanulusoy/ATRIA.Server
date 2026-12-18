using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Helpers;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace ATRIA.Infrastructure.Services.Sms;

// SADECE GELİŞTİRME: SMS göndermez, kodu kendisi üretip log'a yazar. Deneme kredisi harcanmasın diye
// geliştirmenin çoğu bununla yapılır. Canlıda seçilirse uygulama açılmaz (SmsServiceRegistration).
public class LogCodeSender(ILogger<LogCodeSender> logger) : IVerificationCodeSender
{
    private const int CodeLength = 6;

    public Task<VerificationCodeSendResult> SendAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        // Güvenli rastgele sayı (Random değil): 000000 - 999999, baştaki sıfırlar korunur
        string code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString($"D{CodeLength}");

        logger.LogWarning("[SMS-GELİŞTİRME] {Phone} numarasına kod: {Code}", ContactMask.Phone(phoneNumber), code);

        return Task.FromResult(VerificationCodeSendResult.Success(code));
    }
}