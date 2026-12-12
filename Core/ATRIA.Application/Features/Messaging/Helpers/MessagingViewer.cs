using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Helpers;

// Mesajlaşma işlemini yapan kişi: yetki kararları için gereken her şey.
// Departman JWT'de yok (değişebilir); her istekte veritabanından okunur, bu yüzden her zaman güncel.
public record MessagingViewer(Guid UserId, Guid CompanyId, Guid? DepartmentId, bool IsCompanyAdmin)
{
    public static async Task<MessagingViewer?> LoadAsync(UserManager<AppUser> userManager, ICurrentUserService currentUser)
    {
        if (currentUser.UserId is null || currentUser.CompanyId is null)
        {
            return null;
        }

        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId.Value.ToString());
        if (user is null)
        {
            return null;
        }

        bool isCompanyAdmin = currentUser.IsInRole(RoleNames.Manager) || currentUser.IsInRole(RoleNames.HumanResources);
        return new MessagingViewer(user.Id, currentUser.CompanyId.Value, user.DepartmentId, isCompanyAdmin);
    }
}