using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Services;

// Geçmiş ve tutanak işlemlerinin ortak kontrolü: bakan kişiyi yükler, biten toplantıyı yetkiye göre açar.
// Kurallar MeetingHistoryPolicy'de; burası sadece veriyi yükleyip kurala sorar.
public class MeetingHistoryAccess(
    IRepository<Department> departmentRepository,
    IRepository<Meeting> meetingRepository,
    ICurrentUserService currentUser)
{
    // Bakan kişi. Departman yöneticiliği o anki departman kaydından okunur (rol değil).
    public async Task<MeetingHistoryViewer?> LoadViewerAsync()
    {
        if (currentUser.UserId is not Guid userId || currentUser.CompanyId is not Guid companyId)
        {
            return null;
        }

        Department? managedDepartment = await departmentRepository.GetFirstAsync(d => d.ManagerId == userId);

        return new MeetingHistoryViewer(
            userId,
            companyId,
            currentUser.IsInRole(RoleNames.Manager),
            currentUser.IsInRole(RoleNames.HumanResources),
            managedDepartment?.Id);
    }

    // Tutanak için biten toplantıyı yükler (katılımcılar, departman, açan ve yönetici ile).
    // Göremediği toplantı yokmuş gibi: 404 (gizli toplantının varlığı sızmasın). Süren toplantının tutanağı yok: 409.
    public async Task<MeetingMinutesAccess> LoadEndedMeetingAsync(Guid meetingId)
    {
        MeetingHistoryViewer? viewer = await LoadViewerAsync();
        if (viewer is null)
        {
            return MeetingMinutesAccess.Deny("Bu işlem için bir şirkete bağlı olmalısınız.", ErrorType.Forbidden);
        }

        Meeting? meeting = await meetingRepository.GetByIdAsync(
            meetingId, m => m.Participants, m => m.Department, m => m.CreatedBy, m => m.Owner);
        MeetingParticipant? me = meeting?.Participants.FirstOrDefault(p => p.UserId == viewer.UserId);

        if (meeting is null || !MeetingHistoryPolicy.CanSee(meeting, viewer, me))
        {
            return MeetingMinutesAccess.Deny("Toplantı bulunamadı.", ErrorType.NotFound);
        }

        if (meeting.Status != MeetingStatus.Ended)
        {
            return MeetingMinutesAccess.Deny("Toplantı sürüyor; tutanak toplantı bitince hazır olur.", ErrorType.Conflict);
        }

        return MeetingMinutesAccess.Allow(viewer, meeting);
    }
}

// Kontrolün sonucu. İzin varsa Viewer ve Meeting dolu.
public class MeetingMinutesAccess
{
    public MeetingHistoryViewer Viewer { get; private init; } = null!;
    public Meeting Meeting { get; private init; } = null!;

    public string? ErrorMessage { get; private init; }
    public ErrorType ErrorType { get; private init; }

    public bool IsAllowed
    {
        get { return ErrorMessage is null; }
    }

    public BaseResult<T> ToFailure<T>()
    {
        return BaseResult<T>.Fail(ErrorMessage!, ErrorType);
    }

    public static MeetingMinutesAccess Allow(MeetingHistoryViewer viewer, Meeting meeting)
    {
        return new MeetingMinutesAccess { Viewer = viewer, Meeting = meeting };
    }

    public static MeetingMinutesAccess Deny(string message, ErrorType type)
    {
        return new MeetingMinutesAccess { ErrorMessage = message, ErrorType = type };
    }
}