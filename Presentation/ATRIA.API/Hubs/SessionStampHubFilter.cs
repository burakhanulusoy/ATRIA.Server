using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// Açık SignalR bağlantısı bağlanırken aldığı token'la yaşar; şifre değişse de kendiliğinden kopmaz.
// Bu süzgeç her hub çağrısında (ör. ReportActivity) damgayı kontrol eder; eski oturumsa bağlantıyı keser.
// Bağlantı kurulurken kontrol JWT doğrulamasında (SecurityRegistrations, OnTokenValidated) zaten yapılıyor.
// Kararlar: proje notları, "Profilim P5 kararları (18 Aralık 2026)".
public class SessionStampHubFilter : IHubFilter
{
    private const string SessionEndedMessage = "Oturumun sona erdi. Lütfen tekrar giriş yap.";

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        HubCallerContext context = invocationContext.Context;
        string? fingerprint = context.User?.FindFirst(ClaimNames.SecurityStamp)?.Value;

        if (!Guid.TryParse(context.UserIdentifier, out Guid userId))
        {
            context.Abort();
            throw new HubException(SessionEndedMessage);
        }

        ISessionStampValidator validator = invocationContext.ServiceProvider.GetRequiredService<ISessionStampValidator>();
        if (!await validator.IsCurrentAsync(userId, fingerprint, context.ConnectionAborted))
        {
            context.Abort();
            throw new HubException(SessionEndedMessage);
        }

        return await next(invocationContext);
    }
}