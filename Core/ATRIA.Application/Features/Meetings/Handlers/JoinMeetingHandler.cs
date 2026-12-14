using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Handlers;

// "Katıl" düğmesi. Kişinin durumuna göre:
//   İçeride (Admitted) ya da davetli (Invited) -> bilet (davet kabul edilmiş olur)
//   Davetsiz -> katılma isteği, bekleme odası (gizli toplantıda yok)
//   Çıkarılmış -> 403
public class JoinMeetingHandler(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingParticipant> participantRepository,
    ILiveKitService liveKit,
    MeetingNotificationService notifications,
    CallFinisher callFinisher,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<JoinMeetingCommand, BaseResult<MeetingJoinResult>>
{
    public async Task<BaseResult<MeetingJoinResult>> Handle(JoinMeetingCommand request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<MeetingJoinResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        Meeting? meeting = await meetingRepository.GetByIdAsync(request.MeetingId);
        MeetingParticipant? participant = await participantRepository.GetFirstAsync(p =>
            p.MeetingId == request.MeetingId && p.UserId == viewer.UserId);

        // Göremediği toplantı yokmuş gibi (gizli toplantının varlığı sızmasın)
        if (meeting is null || !MeetingPolicy.CanSee(meeting, viewer, participant))
        {
            return BaseResult<MeetingJoinResult>.NotFound("Toplantı bulunamadı.");
        }

        if (meeting.Status != MeetingStatus.Live)
        {
            return BaseResult<MeetingJoinResult>.Conflict("Bu toplantı bitti.");
        }

        if (participant?.Status == MeetingParticipantStatus.Removed)
        {
            return BaseResult<MeetingJoinResult>.Forbidden("Bu toplantıdan çıkarıldınız.");
        }

        // ---------- İÇERİDE YA DA DAVETLİ: bilet ----------
        if (participant is not null
            && (participant.Status == MeetingParticipantStatus.Admitted || participant.Status == MeetingParticipantStatus.Invited))
        {
            // Tek toplantı kuralı (bu toplantının kendisi hariç: sayfayı yenileyen tekrar bilet alabilsin)
            bool inAnotherMeeting = await participantRepository.AnyAsync(p =>
                p.UserId == viewer.UserId && p.IsConnected && p.MeetingId != meeting.Id && p.Meeting.Status == MeetingStatus.Live);
            if (inAnotherMeeting)
            {
                return BaseResult<MeetingJoinResult>.Conflict("Şu an başka bir toplantıdasınız. Önce oradan ayrılın.");
            }

            // Kapasite: odaya BAĞLI kişiler (bekleme odası sayılmaz). Toplantının kapasitesini BURASI uygular;
            // LiveKit odası en fazla 50 kişiyle açılır (yönetici kapasiteyi toplantı sırasında artırabilir).
            int connectedCount = await participantRepository.CountAsync(p =>
                p.MeetingId == meeting.Id && p.IsConnected && p.UserId != viewer.UserId);
            if (connectedCount >= meeting.Capacity)
            {
                return BaseResult<MeetingJoinResult>.Conflict("Toplantı dolu.");
            }

            // Davetli "Katıl" dedi: daveti kabul etmiş olur
            if (participant.Status == MeetingParticipantStatus.Invited)
            {
                participant.Status = MeetingParticipantStatus.Admitted;
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            // Toplantı görüşmeden önemli (14 Aralık 2026 kararı): giriş biletini alan kişinin birebir araması varsa
            // kendiliğinden biter (davetle katılma ve bekleme odasından kabul sonrası "Katıl" buradan geçer)
            await callFinisher.EndOpenCallForUserAsync(viewer.UserId, CallEndReason.JoinedMeeting, cancellationToken);
            string roomName = MeetingRoomNames.For(meeting.Id);
            LiveKitJoinInfo joinInfo = liveKit.CreateJoinInfo(roomName, viewer.UserId, viewer.FullName);

            return BaseResult<MeetingJoinResult>.Success(new MeetingJoinResult
            {
                MeetingId = meeting.Id,
                IsWaiting = false,
                RoomName = roomName,
                ServerUrl = joinInfo.ServerUrl,
                Token = joinInfo.Token
            });
        }

        // ---------- DAVETSİZ: katılma isteği (bekleme odası) ----------
        if (!MeetingPolicy.CanRequestToJoin(meeting))
        {
            return BaseResult<MeetingJoinResult>.NotFound("Toplantı bulunamadı.");
        }

        // Zaten bekliyorsa tekrar bildirim gönderme (çift tıklama yöneticiyi rahatsız etmesin)
        if (participant?.Status == MeetingParticipantStatus.Requested)
        {
            return BaseResult<MeetingJoinResult>.Success(new MeetingJoinResult { MeetingId = meeting.Id, IsWaiting = true });
        }

        // İlk istek ya da reddedildikten sonra yeni istek (aynı satır güncellenir)
        if (participant is null)
        {
            participantRepository.Add(new MeetingParticipant
            {
                CompanyId = viewer.CompanyId,
                MeetingId = meeting.Id,
                UserId = viewer.UserId,
                Status = MeetingParticipantStatus.Requested
            });
        }
        else
        {
            participant.Status = MeetingParticipantStatus.Requested;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await notifications.JoinRequestedAsync(meeting, viewer.UserId, viewer.FullName);

        return BaseResult<MeetingJoinResult>.Success(new MeetingJoinResult { MeetingId = meeting.Id, IsWaiting = true });
    }
}