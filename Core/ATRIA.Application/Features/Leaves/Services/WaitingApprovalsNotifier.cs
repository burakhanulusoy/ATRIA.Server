using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Leaves.Services;

// Onaylayanların zilindeki "3 izin talebi onayını bekliyor" satırı.
// Tek tek ekleyip çıkarmak yerine şirketin bekleyen talepleri yeniden sayılır: kararı başkası verse, talep geri çekilse
// ya da onaylayan değişse de herkesin satırı doğru kalır.
public class WaitingApprovalsNotifier(
    LeaveApproverResolver approverResolver,
    ILeaveReadService leaveReadService,
    INotificationStore notificationStore,
    NotificationSender notifications,
    ILogger<WaitingApprovalsNotifier> logger)
{
    private static readonly LeaveStatus[] PendingStatuses = [LeaveStatus.PendingManager, LeaveStatus.PendingHumanResources];

    public async Task RefreshAsync(Guid companyId)
    {
        try
        {
            Dictionary<Guid, List<LeaveRow>> waiting = await GetWaitingByApproverAsync(companyId);

            // Bekleyeni kalmayanların satırı da kapansın
            List<Guid> openUserIds = await notificationStore.GetOpenGroupUserIdsAsync(companyId, NotificationKind.LeaveApprovalsWaiting);

            foreach (Guid userId in waiting.Keys.Union(openUserIds).ToList())
            {
                List<LeaveRow> leaves = waiting.GetValueOrDefault(userId, []);
                List<string> names = leaves
                    .OrderBy(l => l.CreatedAt)
                    .Select(l => $"{l.FirstName} {l.LastName}")
                    .Distinct()
                    .ToList();

                await notifications.UpdateGroupAsync(
                    companyId, userId, NotificationKind.LeaveApprovalsWaiting,
                    leaves.Count, LeaveNotificationTexts.ApprovalsWaiting(leaves.Count, names));
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Bekleyen izin bildirimleri güncellenemedi. Şirket: {CompanyId}", companyId);
        }
    }

    // OnaylayanId → onayını bekleyen talepler ("İzin onayları" listesindeki kuralın aynısı)
    private async Task<Dictionary<Guid, List<LeaveRow>>> GetWaitingByApproverAsync(Guid companyId)
    {
        LeaveApproverDirectory directory = await approverResolver.LoadAsync(companyId);
        IReadOnlyList<LeaveRow> pending = await leaveReadService.GetLeavesAsync(PendingStatuses, null, null, null);

        return pending
            .SelectMany(l => directory.GetApprovers(l.Status, l.UserId, l.DepartmentId).Select(a => (ApproverId: a.Id, Leave: l)))
            .GroupBy(x => x.ApproverId, x => x.Leave)
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}