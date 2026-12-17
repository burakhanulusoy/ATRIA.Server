using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.CompanySettings.Handlers;

public class UploadCompanyLogoHandler(
    IRepository<Company> companyRepository,
    IImageStorage imageStorage,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    ICurrentUserService currentUser,
    ILogger<UploadCompanyLogoHandler> logger) : IRequestHandler<UploadCompanyLogoCommand, BaseResult<string>>
{
    private const int MinLogoSize = 256;   // Tasarım: "en az 256 piksel"

    public async Task<BaseResult<string>> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<string>.Forbidden("Şirket logosunu sadece müdür değiştirebilir.");
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<string>.NotFound("Şirket bulunamadı.");
        }

        // Dosyayı bir kez belleğe oku (en fazla 10 MB): kontroller ve yükleme aynı baytları kullanır
        using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, cancellationToken);
        byte[] data = buffer.ToArray();

        // ---------- İÇERİK KONTROLÜ ----------
        if (request.ContentType == "image/svg+xml")
        {
            if (!ImageInspector.IsSafeSvg(data))
            {
                return BaseResult<string>.Fail("ContentType",
                    "SVG dosyası kabul edilmedi. Betik (script), bağlantı veya gömülü içerik barındırmayan sade bir SVG yükleyin.",
                    ErrorType.Validation);
            }
        }
        else
        {
            // PNG/JPG: önce dosya imzası, sonra boyut
            if (!await FileSignatures.MatchesContentTypeAsync(new MemoryStream(data), request.ContentType, cancellationToken))
            {
                return BaseResult<string>.Fail("ContentType", "Dosya geçerli bir PNG veya JPG resmi değil.", ErrorType.Validation);
            }

            var size = ImageInspector.GetSize(data, request.ContentType);
            if (size is null || size.Value.Width < MinLogoSize || size.Value.Height < MinLogoSize)
            {
                return BaseResult<string>.Fail("ContentType", $"Logo en az {MinLogoSize}×{MinLogoSize} piksel olmalıdır.", ErrorType.Validation);
            }
        }

        // ---------- YÜKLE, KAYDET, ESKİSİNİ SİL ----------
        string? oldLogoUrl = company.LogoUrl;
        string newLogoUrl = await imageStorage.UploadCompanyLogoAsync(company.Id, new MemoryStream(data), request.ContentType, cancellationToken);

        try
        {
            company.LogoUrl = newLogoUrl;


            // İşlem kaydı: logoyla aynı SaveChanges'te yazılır
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.LogoChanged,
                TargetType = AuditTargetType.Company,
                TargetId = company.Id,
                TargetName = "Şirket logosu",
                TargetDetail = company.Name,
                Summary = oldLogoUrl is null ? "Logo eklendi" : "Logo değiştirildi"
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Veritabanına yazılamadıysa yeni dosya sahipsiz kalmasın
            await imageStorage.DeleteCompanyLogoAsync(newLogoUrl, cancellationToken);
            throw;
        }

        if (oldLogoUrl is not null)
        {
            try
            {
                await imageStorage.DeleteCompanyLogoAsync(oldLogoUrl, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Eski şirket logosu silinemedi: {LogoUrl}", oldLogoUrl);
            }
        }

        return BaseResult<string>.Success(newLogoUrl);
    }
}