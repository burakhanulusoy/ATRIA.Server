using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Auth.Handlers;

public class AcceptKvkkCommandHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    IJwtService jwtService,
    IRepository<Company> companyRepository,
    IImageStorage imageStorage)
    : IRequestHandler<AcceptKvkkCommand, BaseResult<LoginResult>>
{
    public async Task<BaseResult<LoginResult>> Handle(AcceptKvkkCommand request, CancellationToken cancellationToken)
    {
        // Kim onaylıyor? Token'dan.
        AppUser? user = await FindCurrentUserAsync();
        if (user == null)
        {
            return BaseResult<LoginResult>.Unauthorized("Oturum bulunamadı. Lütfen tekrar giriş yapın.");
        }

        // Daha önce onaylamadıysa onay zamanını kaydet. (Onaylamışsa tarihini ezmiyoruz; ilk onay kanıt olarak kalır.)
        if (user.KvkkAcceptedAt == null)
        {
            user.KvkkAcceptedAt = DateTime.UtcNow;
            await userManager.UpdateAsync(user);
        }

        // Güncel durumla yeni token. Şifre de belirlenmişse artık tam token; değilse hâlâ sınırlı.
        LoginResult result = await LoginResultBuilder.BuildAsync(user, userManager, jwtService, companyRepository, imageStorage);
        return BaseResult<LoginResult>.Success(result);
    }

    private async Task<AppUser?> FindCurrentUserAsync()
    {
        Guid? userId = currentUser.UserId;
        if (userId == null)
        {
            return null;
        }

        return await userManager.FindByIdAsync(userId.Value.ToString());
    }
}