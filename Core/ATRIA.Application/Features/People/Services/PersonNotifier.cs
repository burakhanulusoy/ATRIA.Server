using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Services;

// Kişinin işiyle ilgili değişikliklerin bildirimi: kişinin kendisine ve departman yöneticisine.
// Hepsi değişiklik KAYDEDİLDİKTEN sonra çağrılır. Departman ya da yönetici değişince bekleyen izinlerin onaylayanı da
// değişebilir, bu yüzden "onayını bekliyor" satırları da yenilenir.
public class PersonNotifier(NotificationSender notifications, WaitingApprovalsNotifier waitingApprovals)
{
    // Hesabı açıldı ya da yeniden açıldı
    public async Task JoinedAsync(AppUser user, Department department)
    {
        if (department.ManagerId == user.Id)
        {
            await ManagerChangedAsync(user, department);
            return;
        }

        await SendToManagerAsync(department, user, NotificationKind.TeamMemberJoined, PersonNotificationTexts.TeamMemberJoined(user));
    }

    public async Task DepartmentChangedAsync(AppUser user, Department? oldDepartment, Department newDepartment)
    {
        await SendToPersonAsync(user, NotificationKind.DepartmentChanged, PersonNotificationTexts.DepartmentChanged(newDepartment.Name));
        await SendToManagerAsync(oldDepartment, user, NotificationKind.TeamMemberLeft, PersonNotificationTexts.TeamMemberMoved(user, newDepartment.Name));
        await SendToManagerAsync(newDepartment, user, NotificationKind.TeamMemberJoined, PersonNotificationTexts.TeamMemberJoined(user));

        await waitingApprovals.RefreshAsync(newDepartment.CompanyId);
    }

    public async Task ManagerChangedAsync(AppUser newManager, Department department)
    {
        await SendToPersonAsync(newManager, NotificationKind.BecameDepartmentManager, PersonNotificationTexts.BecameDepartmentManager(department.Name));
        await waitingApprovals.RefreshAsync(department.CompanyId);
    }

    public async Task TitleChangedAsync(AppUser user)
    {
        await SendToPersonAsync(user, NotificationKind.TitleChanged, PersonNotificationTexts.TitleChanged(user.Title));
    }

    // Hesabı kapandı. Bekleyen izin satırlarını LeaveNotificationService.NotifyAccountClosedAsync yeniler.
    public async Task AccountClosedAsync(AppUser user, Department? department)
    {
        await SendToManagerAsync(department, user, NotificationKind.TeamMemberLeft, PersonNotificationTexts.TeamMemberClosed(user));
    }

    private async Task SendToPersonAsync(AppUser user, NotificationKind kind, NotificationContent content)
    {
        await notifications.SendAsync(user.CompanyId, user.Id, kind, content);
    }

    // Departmanın yöneticisi yoksa kimseye gitmez
    private async Task SendToManagerAsync(Department? department, AppUser user, NotificationKind kind, NotificationContent content)
    {
        if (department?.ManagerId is Guid managerId && managerId != user.Id)
        {
            await notifications.SendAsync(department.CompanyId, managerId, kind, content, user.Id);
        }
    }
}