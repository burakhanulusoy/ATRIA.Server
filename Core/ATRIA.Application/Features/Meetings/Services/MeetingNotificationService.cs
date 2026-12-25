using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantı bildirimlerinde "KİME gidecek?" kararının verildiği TEK yer.
//   Liste değişti: gizli değilse şirkete; gizliyse sadece davetli ve içeridekilere (varlığı başkasına sızmasın)
//   Katılma isteği: toplantının yöneticisine ve (departman toplantısında, odadaysa) departman yöneticisine
//   Toplantı bitti ve sohbet mesajı: içeridekilere (Admitted); "bitti" bekleme odasındakilere de
// Kayıt bu noktada veritabanına yazılmıştır: bildirim hata verirse işlem geri alınmaz, loga yazılır
// (ekran zaten API'den güncel veriyi okur).
public class MeetingNotificationService(
    IMeetingNotifier notifier,
    IRepository<MeetingParticipant> participantRepository,
    IRepository<Department> departmentRepository,
    IUserReadService userReadService,
    PresenceService presenceService,
    NotificationSender notifications,
    ILogger<MeetingNotificationService> logger)
{
    public async Task MeetingsChangedAsync(Meeting meeting, IReadOnlyCollection<Guid>? alsoNotify = null)
    {
        try
        {
            var message = new MeetingsChangedMessage(meeting.Id);

            if (meeting.Type != MeetingType.Secret)
            {
                await notifier.MeetingsChangedForCompanyAsync(meeting.CompanyId, message);
                return;
            }

            List<MeetingParticipant> audience = await participantRepository.GetWhereAsync(p =>
                p.MeetingId == meeting.Id
                && (p.Status == MeetingParticipantStatus.Invited || p.Status == MeetingParticipantStatus.Admitted));

            List<Guid> userIds = audience
                .Select(p => p.UserId)
                .Concat(alsoNotify ?? Array.Empty<Guid>())
                .Distinct()
                .ToList();

            await notifier.MeetingsChangedForUsersAsync(userIds, message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Toplantı listesi bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    public async Task InvitedAsync(Meeting meeting, IReadOnlyCollection<Guid> userIds, string invitedByName)
    {
        try
        {
            await notifier.InvitationAsync(userIds, new MeetingInvitationMessage(meeting.Id, meeting.Title, invitedByName));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Toplantı daveti bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    public async Task JoinRequestedAsync(Meeting meeting, Guid userId, string fullName)
    {
        try
        {
            List<Guid> admitterIds = await GetAdmitterIdsAsync(meeting);
            await notifier.JoinRequestedAsync(admitterIds, new MeetingJoinRequestedMessage(meeting.Id, userId, fullName));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Katılma isteği bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    // Kararı istek sahibine VE kabul edebilen herkese: diğer kabul eden de bekleme listesini günceller
    public async Task JoinRequestDecidedAsync(Meeting meeting, Guid userId, bool admitted)
    {
        try
        {
            List<Guid> userIds = await GetAdmitterIdsAsync(meeting);
            userIds.Add(userId);
            await notifier.JoinRequestDecidedAsync(userIds.Distinct().ToList(), new MeetingJoinRequestDecidedMessage(meeting.Id, userId, admitted));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Katılma kararı bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    public async Task InvitationDeclinedAsync(Meeting meeting, Guid userId, string fullName)
    {
        try
        {
            await notifier.InvitationDeclinedAsync(meeting.OwnerId, new MeetingInvitationDeclinedMessage(meeting.Id, userId, fullName));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Davet reddi bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    // meeting.Participants yüklü olmalı (MeetingCloser yükler)
    public async Task MeetingEndedAsync(Meeting meeting)
    {
        try
        {
            List<Guid> userIds = meeting.Participants
                .Where(p => p.Status == MeetingParticipantStatus.Admitted || p.Status == MeetingParticipantStatus.Requested)
                .Select(p => p.UserId)
                .ToList();

            await notifier.EndedAsync(userIds, new MeetingEndedMessage(meeting.Id, meeting.EndReason ?? MeetingEndReason.AutoClosed));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Toplantı bitti bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    // Toplantı bitti, daveti hiç cevaplamamış kişilerin ziline (meeting.Participants yüklü olmalı)
    public async Task InvitationsMissedAsync(Meeting meeting)
    {
        try
        {
            List<MeetingParticipant> missed = meeting.Participants
                .Where(p => p.Status == MeetingParticipantStatus.Invited)
                .ToList();

            if (missed.Count == 0)
            {
                return;
            }

            List<Guid> inviterIds = missed.Select(p => p.InvitedById ?? meeting.OwnerId).Distinct().ToList();
            IReadOnlyList<UserCardRow> inviters = await userReadService.GetUserCardsAsync(meeting.CompanyId, inviterIds);
            Dictionary<Guid, string> names = inviters.ToDictionary(i => i.Id, i => $"{i.FirstName} {i.LastName}");

            foreach (MeetingParticipant participant in missed)
            {
                string inviterName = names.GetValueOrDefault(participant.InvitedById ?? meeting.OwnerId, "Toplantı yöneticisi");
                await notifications.SendAsync(meeting.CompanyId, participant.UserId, NotificationKind.MeetingInvitationMissed,
                    PersonNotificationTexts.MissedInvitation(meeting.Title, inviterName), meeting.Id);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Kaçırılan davet bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    public async Task RemovedAsync(Meeting meeting, Guid userId)
    {
        try
        {
            await notifier.RemovedAsync(userId, new MeetingRemovedMessage(meeting.Id, meeting.Title));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Çıkarılma bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    public async Task UnmuteRequestedAsync(Meeting meeting, Guid userId, string requestedByName)
    {
        try
        {
            await notifier.UnmuteRequestedAsync(userId, new MeetingUnmuteRequestedMessage(meeting.Id, requestedByName));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Mikrofon açma isteği gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    // meeting.Participants yüklü olmalı (MeetingAccessService yükler)
    public async Task ChatMessageAsync(Meeting meeting, MeetingMessageResult message)
    {
        try
        {
            List<Guid> userIds = meeting.Participants
                .Where(p => p.Status == MeetingParticipantStatus.Admitted)
                .Select(p => p.UserId)
                .ToList();

            await notifier.ChatMessageAsync(userIds, new MeetingChatMessage(
                meeting.Id, message.Id, message.SenderId, message.SenderName, message.Content, message.SentAt));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Toplantı sohbet mesajı yayınlanamadı. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    // Yönetici değişti: içeridekilere (meeting.Participants yüklü olmalı)
    public async Task OwnerChangedAsync(Meeting meeting, string newOwnerName, string previousOwnerName, MeetingOwnerChangeReason reason)
    {
        try
        {
            List<Guid> userIds = meeting.Participants
                .Where(p => p.Status == MeetingParticipantStatus.Admitted)
                .Select(p => p.UserId)
                .ToList();

            await notifier.OwnerChangedAsync(userIds, new MeetingOwnerChangedMessage(
                meeting.Id, meeting.OwnerId, newOwnerName, previousOwnerName, reason));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Yönetici değişikliği bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }

    // Görev listesi değişti: içeridekilere (meeting.Participants yüklü olmalı)
    public async Task TasksChangedAsync(Meeting meeting)
    {
        try
        {
            List<Guid> userIds = meeting.Participants
                .Where(p => p.Status == MeetingParticipantStatus.Admitted)
                .Select(p => p.UserId)
                .ToList();

            await notifier.TasksChangedAsync(userIds, new MeetingTasksChangedMessage(meeting.Id));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Görev listesi bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }


    // Not almanın durumu değişti. onlyTo boşsa içeridekilerin hepsine (meeting.Participants yüklü olmalı).
    public async Task NotesChangedAsync(Meeting meeting, IReadOnlyCollection<Guid>? onlyTo = null)
    {
        try
        {
            List<Guid> userIds = (onlyTo ?? meeting.Participants
                    .Where(p => p.Status == MeetingParticipantStatus.Admitted)
                    .Select(p => p.UserId))
                .Distinct()
                .ToList();

            await notifier.NotesChangedAsync(userIds, new MeetingNotesChangedMessage(meeting.Id));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Not alma bildirimi gönderilemedi. Toplantı: {MeetingId}", meeting.Id);
        }
    }


    // Kişiler odaya girdi/çıktı: ofisteki "Toplantıda" durumları güncellensin
    public async Task PresenceChangedAsync(Guid companyId, IReadOnlyCollection<Guid> userIds)
    {
        try
        {
            await presenceService.BroadcastAsync(companyId, userIds);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Toplantı sonrası durum yayını yapılamadı. Şirket: {CompanyId}", companyId);
        }
    }


    // Kabul edebilenler (MeetingPolicy.CanAdmit ile aynı kural): yönetici + odadaysa departman yöneticisi
    private async Task<List<Guid>> GetAdmitterIdsAsync(Meeting meeting)
    {
        var admitterIds = new List<Guid> { meeting.OwnerId };

        if (meeting.Type != MeetingType.Department || meeting.DepartmentId is null)
        {
            return admitterIds;
        }

        Department? department = await departmentRepository.GetByIdAsync(meeting.DepartmentId.Value);
        if (department?.ManagerId is Guid managerId && managerId != meeting.OwnerId)
        {
            bool managerIsInRoom = await participantRepository.AnyAsync(p =>
                p.MeetingId == meeting.Id && p.UserId == managerId && p.IsConnected);

            if (managerIsInRoom)
            {
                admitterIds.Add(managerId);
            }
        }

        return admitterIds;
    }
}