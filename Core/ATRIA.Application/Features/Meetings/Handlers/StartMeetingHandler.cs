using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Application.Features.Meetings.Commands;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Meetings.Handlers;

public class StartMeetingHandler(
    UserManager<AppUser> userManager,
    IRepository<Meeting> meetingRepository,
    IRepository<MeetingParticipant> participantRepository,
    IRepository<Company> companyRepository,
    IUserReadService userReadService,
    ILiveKitService liveKit,
    MeetingNotificationService notifications,
    CallFinisher callFinisher,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<StartMeetingCommand, BaseResult<MeetingJoinResult>>
{
    public async Task<BaseResult<MeetingJoinResult>> Handle(StartMeetingCommand request, CancellationToken cancellationToken)
    {
        MeetingViewer? viewer = await MeetingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<MeetingJoinResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // 1) Bu türü açabilir mi? (kural MeetingPolicy'de)
        string? whyNot = MeetingPolicy.WhyCannotStart(request.Type, viewer);
        if (whyNot is not null)
        {
            return BaseResult<MeetingJoinResult>.Forbidden(whyNot);
        }

        // 2) Tek toplantı kuralı: başka bir toplantıya bağlıyken yenisi açılamaz
        bool inAnotherMeeting = await participantRepository.AnyAsync(p =>
            p.UserId == viewer.UserId && p.IsConnected && p.Meeting.Status == MeetingStatus.Live);
        if (inAnotherMeeting)
        {
            return BaseResult<MeetingJoinResult>.Conflict("Şu an başka bir toplantıdasınız. Önce oradan ayrılın.");
        }

        // 3) Davetliler: kendisi çıkarılır, aynı kişi iki kez yazılmışsa bir kez sayılır.
        //    Hepsi bu şirketin hesabı açık kişileri olmalı (taslak ve kapalı hesaplar davet edilemez).
        List<Guid> inviteeIds = (request.InviteeIds ?? []).Distinct().Where(id => id != viewer.UserId).ToList();
        if (request.Type == MeetingType.Secret && inviteeIds.Count == 0)
        {
            return BaseResult<MeetingJoinResult>.Fail("InviteeIds", "Gizli toplantı için en az bir kişi davet edin.", ErrorType.Validation);
        }

        if (inviteeIds.Count > 0)
        {
            IReadOnlyList<UserCardRow> cards = await userReadService.GetUserCardsAsync(viewer.CompanyId, inviteeIds, cancellationToken);
            int validCount = cards.Count(c => c.Status == AccountStatus.Active || c.Status == AccountStatus.PendingFirstLogin);
            if (validCount != inviteeIds.Count)
            {
                return BaseResult<MeetingJoinResult>.NotFound("Davet edilen kişilerden bazıları bulunamadı.");
            }
        }

        // 4) Kapasite şirketin varsayılanıyla başlar (yönetici toplantı sırasında artırabilir: 3. adım)
        Company? company = await companyRepository.GetByIdAsync(viewer.CompanyId);
        int capacity = company?.MeetingCapacity ?? 10;

        var meeting = new Meeting
        {
            CompanyId = viewer.CompanyId,
            Title = string.IsNullOrWhiteSpace(request.Title) ? MeetingTitles.Default(viewer.FirstName, viewer.LastName) : request.Title.Trim(),
            Type = request.Type,
            DepartmentId = request.Type == MeetingType.Department ? viewer.DepartmentId : null,   // Açanın kendi katı
            CreatedById = viewer.UserId,
            OwnerId = viewer.UserId,
            Status = MeetingStatus.Live,
            Capacity = capacity,
            StartedAt = DateTime.UtcNow
        };
        meetingRepository.Add(meeting);

        // Açan kişi içeride (yönetici); davetliler bekleme odasına girmeden katılabilir
        participantRepository.Add(new MeetingParticipant
        {
            CompanyId = viewer.CompanyId,
            MeetingId = meeting.Id,
            UserId = viewer.UserId,
            Status = MeetingParticipantStatus.Admitted
        });

        foreach (Guid inviteeId in inviteeIds)
        {
            participantRepository.Add(new MeetingParticipant
            {
                CompanyId = viewer.CompanyId,
                MeetingId = meeting.Id,
                UserId = inviteeId,
                Status = MeetingParticipantStatus.Invited,
                InvitedById = viewer.UserId
            });
        }

        // 5) ÖNCE LiveKit odası, SONRA kayıt: LiveKit'e ulaşılamazsa hata fırlar ve hiçbir şey kaydedilmez
        //    (veritabanında odası olmayan "sürüyor" bir toplantı kalmaz). Id kayıttan önce belli (Guid v7).
        string roomName = MeetingRoomNames.For(meeting.Id);
        //    LiveKit odası her zaman en fazla 50 kişiyle açılır: yönetici toplantı sırasında kapasiteyi artırabildiği için.
        //    Toplantının kendi kapasitesini "Katıl" kontrol eder (JoinMeetingHandler).
        await liveKit.EnsureRoomAsync(roomName, MeetingLimits.MaxCapacity, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 6) Bildirimler: listeler güncellensin, davetlilere pencere açılsın
        await notifications.MeetingsChangedAsync(meeting);
        if (inviteeIds.Count > 0)
        {
            await notifications.InvitedAsync(meeting, inviteeIds, viewer.FullName);
        }
        // Toplantı görüşmeden önemli (14 Aralık 2026 kararı): açanın birebir araması varsa kendiliğinden biter
        await callFinisher.EndOpenCallForUserAsync(viewer.UserId, CallEndReason.JoinedMeeting, cancellationToken);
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
}