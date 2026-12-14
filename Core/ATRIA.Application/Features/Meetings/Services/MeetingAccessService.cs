using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantı İÇİNDEKİ işlemlerin ortak kontrolü (her handler'da aynı 5 kontrolü tekrar yazmamak için):
//   kişi bir şirkete bağlı mı -> toplantı var mı ve görebiliyor mu -> sürüyor mu -> yetkisi var mı
// ForOwnerAsync: yönetim işleri (sessize alma, çıkarma, devretme, kapasite, bitirme).
// ForParticipantAsync: içerideki herkesin işleri (sohbet, el kaldırma).
// Toplantı KATILIMCILARIYLA birlikte ve takip edilerek yüklenir: handler değişiklik yapıp kaydedebilir.
public class MeetingAccessService(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    ICurrentUserService currentUser)
{
    public async Task<MeetingAccess> ForOwnerAsync(Guid meetingId)
    {
        return await LoadAsync(meetingId, requireOwner: true);
    }

    public async Task<MeetingAccess> ForParticipantAsync(Guid meetingId)
    {
        return await LoadAsync(meetingId, requireOwner: false);
    }

    private async Task<MeetingAccess> LoadAsync(Guid meetingId, bool requireOwner)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return MeetingAccess.Deny("Bu işlem için bir şirkete bağlı olmalısınız.", ErrorType.Forbidden);
        }

        Meeting? meeting = await meetingRepository.GetByIdAsync(meetingId, m => m.Participants);
        MeetingParticipant? me = meeting?.Participants.FirstOrDefault(p => p.UserId == viewer.UserId);

        // Göremediği toplantı yokmuş gibi (gizli toplantının varlığı sızmasın)
        if (meeting is null || !MeetingPolicy.CanSee(meeting, viewer, me))
        {
            return MeetingAccess.Deny("Toplantı bulunamadı.", ErrorType.NotFound);
        }

        if (meeting.Status != MeetingStatus.Live)
        {
            return MeetingAccess.Deny("Bu toplantı bitti.", ErrorType.Conflict);
        }

        if (requireOwner && !MeetingPolicy.CanManage(meeting, viewer))
        {
            return MeetingAccess.Deny("Bunu toplantının yöneticisi yapabilir.", ErrorType.Forbidden);
        }

        if (me is null || me.Status != MeetingParticipantStatus.Admitted)
        {
            return MeetingAccess.Deny("Bunun için toplantıda olmalısınız.", ErrorType.Forbidden);
        }

        return MeetingAccess.Allow(viewer, meeting, me);
    }
}

// Kontrolün sonucu. İzin varsa Viewer, Meeting ve Me dolu; yoksa hata mesajı ve türü.
public class MeetingAccess
{
    public MeetingViewer Viewer { get; private init; } = null!;
    public Meeting Meeting { get; private init; } = null!;
    public MeetingParticipant Me { get; private init; } = null!;     // İşlemi yapan kişinin katılımcı satırı

    public string? ErrorMessage { get; private init; }
    public ErrorType ErrorType { get; private init; }

    public bool IsAllowed
    {
        get { return ErrorMessage is null; }
    }

    // Handler'ın dönüş tipine çevirir: return access.ToFailure<bool>();
    public BaseResult<T> ToFailure<T>()
    {
        return BaseResult<T>.Fail(ErrorMessage!, ErrorType);
    }

    public static MeetingAccess Allow(MeetingViewer viewer, Meeting meeting, MeetingParticipant me)
    {
        return new MeetingAccess { Viewer = viewer, Meeting = meeting, Me = me };
    }

    public static MeetingAccess Deny(string message, ErrorType type)
    {
        return new MeetingAccess { ErrorMessage = message, ErrorType = type };
    }
}