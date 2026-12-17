using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class RemoveProfilePhotoHandler(
    UserManager<AppUser> userManager,
    IImageStorage imageStorage,
    IAuditLog auditLog, AuditPersonDescriber personDescriber,
    ICurrentUserService currentUser) : IRequestHandler<RemoveProfilePhotoCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RemoveProfilePhotoCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<bool>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status == AccountStatus.Closed)
        {
            return BaseResult<bool>.Conflict("Kapatılmış bir hesabın fotoğrafı değiştirilemez.");
        }

        // Fotoğraf zaten yoksa yapılacak bir şey yok; yine de başarılı dönüyoruz (aynı sonuç)
        if (user.ProfilePhotoPath is null)
        {
            return BaseResult<bool>.Success(true);
        }

        // Bu kez ÖNCE veritabanı: kayıt temizlenince kimse artık bu dosyayı göstermez, sonra dosya silinir
        string path = user.ProfilePhotoPath;
        user.ProfilePhotoPath = null;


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
                Summary = "Kaldırıldı"
            }, cancellationToken);
        }


        IdentityResult result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BaseResult<bool>.Fail(result.Errors);
        }

        await imageStorage.DeleteProfilePhotoAsync(path, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}