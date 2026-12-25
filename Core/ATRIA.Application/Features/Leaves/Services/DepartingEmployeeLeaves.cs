using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Services;

// Hesabı kapanan kişinin bekleyen talepleri ve başlamamış izinleri iptal olur: onay listesinde sahipsiz talep kalmaz.
// Başlamış ve bitmiş izinlere dokunulmaz, izin defteri ve raporlar için geçmiş kaydıdır.
public class DepartingEmployeeLeaves(
    IRepository<LeaveRequest> leaveRepository,
    IRepository<LeaveRequestHistory> historyRepository,
    LeaveHistoryFactory historyFactory)
{
    private const string Note = "Hesap kapatıldığı için iptal edildi.";

    // Kaydetmez: hesabı kapatan işlem kendi değişiklikleriyle birlikte kaydeder. Dönüş: iptal edilenler.
    public async Task<IReadOnlyList<LeaveRequest>> CancelAsync(Guid userId, Guid closedById)
    {
        DateOnly today = LeaveRules.TodayInTurkey();
        List<LeaveRequest> open = await leaveRepository.GetWhereAsync(l => l.UserId == userId
            && (l.Status == LeaveStatus.PendingManager
                || l.Status == LeaveStatus.PendingHumanResources
                || (l.Status == LeaveStatus.Approved && l.StartDate > today)));

        var cancelled = new List<LeaveRequest>();
        foreach (Guid leaveId in open.Select(l => l.Id))
        {
            // Takip edilen kayıt yeniden okunur: aynı anda biri onay verirse xmin tutmaz ve 409 döner
            LeaveRequest leave = (await leaveRepository.GetByIdAsync(leaveId))!;
            leave.Status = LeaveStatus.Cancelled;
            historyRepository.Add(await historyFactory.CreateAsync(leave, LeaveAction.Cancelled, closedById, Note));
            cancelled.Add(leave);
        }

        return cancelled;
    }
}