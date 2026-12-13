using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.Meetings.Services;

// Toplantı bildirimlerinde "KİME gidecek?" kararının verildiği TEK yer.
//   Liste değişti: gizli değilse şirkete; gizliyse sadece davetli ve içeridekilere (varlığı başkasına sızmasın)
//   Katılma isteği: toplantının yöneticisine ve (departman toplantısında, odadaysa) departman yöneticisine
// Kayıt bu noktada veritabanına yazılmıştır: bildirim hata verirse işlem geri alınmaz, loga yazılır
// (ekran zaten API'den güncel veriyi okur).
public class MeetingNotificationService(
    IMeetingNotifier notifier,
    IRepository<MeetingParticipant> participantRepository,
    IRepository<Department> departmentRepository,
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