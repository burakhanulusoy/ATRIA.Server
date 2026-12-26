using ATRIA.Application.Contracts.Infrastructure;

namespace ATRIA.IntegrationTests.Setup;

// Cloudflare'in yerine geçer: token geldiyse "insan" der, gelmediyse gerçeği gibi reddeder
public sealed class FakeTurnstileVerifier : ITurnstileVerifier
{
    public Task<TurnstileVerdict> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(string.IsNullOrEmpty(token) ? TurnstileVerdict.Missing : TurnstileVerdict.Passed);
    }
}