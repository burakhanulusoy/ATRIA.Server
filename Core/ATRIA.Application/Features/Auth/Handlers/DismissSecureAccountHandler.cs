using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Services;
using MediatR;

namespace ATRIA.Application.Features.Auth.Handlers;

// "Bu işlemi ben yaptım": bağlantı kullanılmış sayılır, başka bir şey yapılmaz (kayıt da yazılmaz).
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class DismissSecureAccountHandler(
    SuspiciousActivityLinks links,
    IUnitOfWork unitOfWork) : IRequestHandler<DismissSecureAccountCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DismissSecureAccountCommand request, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;

        OpenLink? link = await links.FindAsync(request.Token, now, cancellationToken);
        if (link is null)
        {
            return BaseResult<bool>.Fail(SecureAccountMessages.LinkInvalid);
        }

        link.Token.UsedAt = now;   // Tek kullanımlık
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}