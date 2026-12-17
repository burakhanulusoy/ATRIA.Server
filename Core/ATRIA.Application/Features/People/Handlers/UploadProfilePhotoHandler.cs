using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.People.Handlers;

public class UploadProfilePhotoHandler(
    UserManager<AppUser> userManager,
    IImageStorage imageStorage,
    IAuditLog auditLog, AuditPersonDescriber personDescriber,
    ICurrentUserService currentUser,
    ILogger<UploadProfilePhotoHandler> logger) : IRequestHandler<UploadProfilePhotoCommand, BaseResult<string>>
{
    public async Task<BaseResult<string>> Handle(UploadProfilePhotoCommand request, CancellationToken cancellationToken)
    {
        // 1) Kişi bu şirketin mi? (AppUser'da şirket filtresi yok, elle kontrol)
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<string>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status == AccountStatus.Closed)
        {
            return BaseResult<string>.Conflict("Kapatılmış bir hesabın fotoğrafı değiştirilemez.");
        }

        // 2) İçerik gerçekten JPG/PNG mi? (dosya imzası)
        if (!await FileSignatures.MatchesContentTypeAsync(request.Content, request.ContentType, cancellationToken))
        {
            return BaseResult<string>.Fail("ContentType", "Dosya geçerli bir JPG veya PNG resmi değil.", ErrorType.Validation);
        }

        // 3) ÖNCE yeni dosyayı yükle, SONRA veritabanını güncelle.
        // Ters sırada yapsaydık, yükleme başarısız olunca veritabanı olmayan bir dosyayı gösterirdi.
        string? oldPath = user.ProfilePhotoPath;
        string newPath = await imageStorage.UploadProfilePhotoAsync(user.CompanyId.Value, user.Id, request.Content, request.ContentType, cancellationToken);

        user.ProfilePhotoPath = newPath;


        // İşlem kaydı (İK ya da müdür başkasının fotoğrafını değiştirdiyse; kişinin kendi fotoğrafı kayda girmez).
        // UpdateAsync aynı DbContext'in SaveChanges'ini çağırır, kayıt fotoğrafla birlikte yazılır.
        if (user.Id != currentUser.UserId)
        {
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.PhotoChanged,
                TargetType = AuditTargetType.Person,
                TargetId = user.Id,
                TargetName = user.FullName,
                TargetDetail = await personDescriber.DescribeAsync(user),
                Summary = "Yüklendi"
            }, cancellationToken);
        }

        IdentityResult result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            // Veritabanı güncellenemediyse yüklenen dosya sahipsiz kalmasın
            await imageStorage.DeleteProfilePhotoAsync(newPath, cancellationToken);
            return BaseResult<string>.Fail(result.Errors);
        }

        // 4) Eski fotoğrafı sil. Veritabanı zaten güncellendi; silme başarısız olursa işlemi bozmuyoruz,
        // sadece kayda yazıyoruz (kullanıcı yeni fotoğrafını görür, eski dosya Azure'da sahipsiz kalır).
        if (oldPath is not null)
        {
            try
            {
                await imageStorage.DeleteProfilePhotoAsync(oldPath, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Eski profil fotoğrafı silinemedi: {Path}", oldPath);
            }
        }

        return BaseResult<string>.Success(imageStorage.GetProfilePhotoUrl(newPath)!);
    }
}