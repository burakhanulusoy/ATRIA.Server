using ATRIA.Application.Contracts.Infrastructure;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace ATRIA.IntegrationTests.Setup;

// TurkeySMS'in yerine geçer: kodu telefona göndermez, aklında tutar. Test "telefona gelen kodu" buradan okur.
public sealed class FakeCodeSender : IVerificationCodeSender
{
    private readonly ConcurrentDictionary<string, string> lastCodes = new();

    public Task<VerificationCodeSendResult> SendAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        string code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        lastCodes[phoneNumber] = code;

        return Task.FromResult(VerificationCodeSendResult.Success(code));
    }

    // Bu numaraya giden son kod; hiç gitmediyse null
    public string? FindLastCode(string phoneNumber)
    {
        return lastCodes.GetValueOrDefault(phoneNumber);
    }
}