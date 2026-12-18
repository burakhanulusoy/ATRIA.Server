using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Auth.Handlers;

// "Hesabınızı güvenliğe alalım mı?" sayfasının bilgisi. Bileti HARCAMAZ; kayıt da yazmaz.
// Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
public class PreviewSecureAccountHandler(
    SuspiciousActivityLinks links,
    IRepository<Company> companyRepository) : IRequestHandler<PreviewSecureAccountCommand, BaseResult<SecureAccountPreviewResult>>
{
    private const string UnknownText = "Bilinmiyor";

    public async Task<BaseResult<SecureAccountPreviewResult>> Handle(PreviewSecureAccountCommand request, CancellationToken cancellationToken)
    {
        OpenLink? link = await links.FindAsync(request.Token, DateTime.UtcNow, cancellationToken);
        if (link is null)
        {
            return BaseResult<SecureAccountPreviewResult>.Fail(SecureAccountMessages.LinkInvalid);
        }

        (SecurityToken token, AppUser user) = link;
        Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;

        return BaseResult<SecureAccountPreviewResult>.Success(new SecureAccountPreviewResult(
            EventTitle: token.ContextTitle ?? "Hesabınızda bir değişiklik",
            OccurredAt: token.ContextOccurredAt,
            DeviceText: token.ContextDevice ?? UnknownText,
            IpAddressText: IpAddressDisplay.Format(token.ContextIpAddress),
            PersonName: user.FullName,
            CompanyName: company?.Name ?? "Atria",
            ExpiresAt: token.ExpiresAt));
    }
}