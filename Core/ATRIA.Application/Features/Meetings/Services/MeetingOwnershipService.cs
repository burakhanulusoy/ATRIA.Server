using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Services;

// Yöneticiliğin el değiştirdiği TEK yer. Üç yoldan çağrılır:
//   "Yönetici yap" (TransferOwnershipHandler)               -> TransferAsync, Transferred
//   Yönetici "Sadece ayrıl" dedi (LeaveMeetingHandler)       -> HandOverAsync, OwnerLeft
//   Yöneticinin bağlantısı koptu, 60 sn dönmedi (job, temizlik) -> HandOverAsync, OwnerDisconnected
// Sıradaki kişinin kim olduğu kuralı MeetingPolicy.PickNextOwner'da.
// meeting: katılımcılarıyla birlikte ve TAKİP EDİLEREK yüklenmiş olmalı.
public class MeetingOwnershipService(
    IUserReadService userReadService,
    IRepository<Department> departmentRepository,
    MeetingNotificationService notifications,
    IUnitOfWork unitOfWork)
{
    // Sıradaki kişiye devreder. Cevap: yeni yöneticinin Id'si; odada başka kimse yoksa null (hiçbir şey değişmez).
    public async Task<Guid?> HandOverAsync(Meeting meeting, MeetingOwnerChangeReason reason, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<UserContactRow> managers = await userReadService.GetActiveUsersInRoleAsync(meeting.CompanyId, RoleNames.Manager, cancellationToken);

        Guid? departmentManagerId = null;
        if (meeting.Type == MeetingType.Department && meeting.DepartmentId is Guid departmentId)
        {
            Department? department = await departmentRepository.GetByIdAsync(departmentId);
            departmentManagerId = department?.ManagerId;
        }

        MeetingParticipant? next = MeetingPolicy.PickNextOwner(meeting, managers.Select(m => m.Id).ToHashSet(), departmentManagerId);
        if (next is null)
        {
            return null;
        }

        await TransferAsync(meeting, next.UserId, reason, cancellationToken);
        return next.UserId;
    }

    public async Task TransferAsync(Meeting meeting, Guid newOwnerId, MeetingOwnerChangeReason reason, CancellationToken cancellationToken = default)
    {
        Guid previousOwnerId = meeting.OwnerId;

        meeting.OwnerId = newOwnerId;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Bildirimdeki adlar: "Zeynep Arslan'ın bağlantısı koptu, yönetici artık Ahmet Yılmaz"
        IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(meeting.CompanyId, [previousOwnerId, newOwnerId], cancellationToken);
        string NameOf(Guid userId)
        {
            UserCardRow? card = cards.FirstOrDefault(c => c.Id == userId);
            return card is null ? string.Empty : $"{card.FirstName} {card.LastName}";
        }

        await notifications.OwnerChangedAsync(meeting, NameOf(newOwnerId), NameOf(previousOwnerId), reason);
        await notifications.MeetingsChangedAsync(meeting);   // Listelerde ve toplantı sayfasında yönetici değişsin
    }
}