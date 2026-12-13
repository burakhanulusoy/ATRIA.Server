using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Toplantı işlemini yapan kişi: yetki kararları için gereken her şey.
// Departman JWT'de yok (değişebilir); her istekte veritabanından okunur (MessagingViewer ile aynı mantık).
public record MeetingViewer(
    Guid UserId,
    Guid CompanyId,
    Guid? DepartmentId,
    string FirstName,
    string LastName,
    bool IsManager,             // Müdür
    bool IsDepartmentManager)   // Departman yöneticisi rolü
{
    public string FullName
    {
        get { return $"{FirstName} {LastName}"; }
    }

    public static async Task<MeetingViewer?> LoadAsync(UserManager<AppUser> userManager, ICurrentUserService currentUser)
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

        return new MeetingViewer(
            user.Id,
            currentUser.CompanyId.Value,
            user.DepartmentId,
            user.FirstName,
            user.LastName,
            currentUser.IsInRole(RoleNames.Manager),
            currentUser.IsInRole(RoleNames.DepartmentManager));
    }
}