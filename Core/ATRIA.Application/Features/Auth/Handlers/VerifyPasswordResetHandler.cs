using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Verification.Models;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Auth.Handlers;

// Şifremi unuttum, 2. ekran: kod doğruysa 10 dakikalık, tek kullanımlık sıfırlama bileti verir.
// Yanlış kod, süresi dolan kod, hakkı biten kod ve olmayan hesap için TEK mesaj; kalan hak gösterilmez
// (hesabı olmayan bir ad için "kalan hak" çıkmayacağından hesap anlaşılırdı).
// Kararlar: proje notları, "Profilim P4 kararları (18 Aralık 2026)".
public class VerifyPasswordResetHandler(
    PasswordResetAccountFinder accountFinder,
    VerificationCodeService codeService,
    ISecurityTokenStore tokenStore,
    IUnitOfWork unitOfWork) : IRequestHandler<VerifyPasswordResetCommand, BaseResult<PasswordResetTicketResult>>
{
    public static readonly TimeSpan TicketLifetime = TimeSpan.FromMinutes(10);

    public async Task<BaseResult<PasswordResetTicketResult>> Handle(VerifyPasswordResetCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await accountFinder.FindEligibleAsync(request.CompanyCode, request.LoginName);
        if (user is null)
        {
            return InvalidCode();
        }

        CodeVerifyResult verified = await codeService.VerifyAsync(
            user, VerificationPurpose.PasswordReset, request.Code, user.PhoneNumber!, cancellationToken);
        if (!verified.Succeeded)
        {
            return InvalidCode();
        }

        // Yeni bilet eskisini iptal eder; kullanıcıya biletin kendisi bir kez döner, tabloya özeti yazılır
        DateTime now = DateTime.UtcNow;
        await tokenStore.RevokeActiveAsync(user.Id, SecurityTokenPurpose.PasswordReset, now, cancellationToken);

        (string value, string hash) = SecureToken.Create();
        var ticket = new SecurityToken
        {
            UserId = user.Id,
            Purpose = SecurityTokenPurpose.PasswordReset,
            TokenHash = hash,
            ExpiresAt = now + TicketLifetime
        };

        tokenStore.Add(ticket);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<PasswordResetTicketResult>.Success(new PasswordResetTicketResult(value, ticket.ExpiresAt));
    }

    private static BaseResult<PasswordResetTicketResult> InvalidCode()
    {
        return BaseResult<PasswordResetTicketResult>.Fail(nameof(VerifyPasswordResetCommand.Code), PasswordResetMessages.InvalidCode);
    }
}