using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Auth.Handlers;

public class LogoutCommandHandler(
    IRepository<RefreshToken> refreshTokenRepository,
    IUnitOfWork unitOfWork,
    IJwtService jwtService)
    : IRequestHandler<LogoutCommand, BaseResult<object>>
{
    public async Task<BaseResult<object>> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            string tokenHash = jwtService.HashRefreshToken(request.RefreshToken);
            RefreshToken? storedToken = await refreshTokenRepository.GetFirstAsync(t => t.TokenHash == tokenHash);

            if (storedToken != null && storedToken.RevokedAt == null)
            {
                storedToken.RevokedAt = DateTime.UtcNow;
                refreshTokenRepository.Update(storedToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        // Token bulunsa da bulunmasa da HEP başarılı dönüyoruz: çıkış her durumda tamamlanmış sayılır,
        // ve "bu token var mı" bilgisini dışarıya vermemiş oluruz.
        return BaseResult<object>.Success();
    }
}