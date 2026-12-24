using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Geçmişe bakan kişi. Departman yöneticiliği rolden değil departman kaydından okunur (o an yöneticisi olduğu departman):
// yöneticilikten ayrılan kişi o departmanın katılmadığı toplantılarını artık görmez.
public record MeetingHistoryViewer(
    Guid UserId,
    Guid CompanyId,
    bool IsManager,                 // Müdür
    bool IsHumanResources,          // İK
    Guid? ManagedDepartmentId);     // Yöneticisi olduğu departman (yoksa null)

// BİTEN toplantıların (geçmiş, tutanak, Excel, PDF) kuralları TEK yerde (14 Aralık 2026 kararları).
// Süren toplantıların kuralları MeetingPolicy'de. Listenin SQL karşılığı MeetingReadService.VisibleEndedMeetings'te, aynı kural.
public static class MeetingHistoryPolicy
{
    // Görebilir mi?
    //   Gizli: sadece müdür (katılımcılar da bittikten sonra göremez: başlık ve kişiler bir arkadaşın ekranından okunmasın)
    //   Müdür ve İK: hepsi
    //   Diğerleri: odaya en az bir kez girdiği toplantılar + yöneticisi olduğu departmanın departman toplantıları
    //   (davet edilip gelmediği toplantı görünmez)
    public static bool CanSee(Meeting meeting, MeetingHistoryViewer viewer, MeetingParticipant? myParticipant)
    {
        if (meeting.Type == MeetingType.Secret)
        {
            return viewer.IsManager;
        }

        if (viewer.IsManager || viewer.IsHumanResources)
        {
            return true;
        }

        if (myParticipant is not null && myParticipant.FirstJoinedAt is not null)
        {
            return true;
        }

        return IsManagedDepartmentMeeting(meeting, viewer);
    }

    // Sadece özeti görebilir mi? Tutanağı görebilen herkes ve özeti paylaşılan kişi (tutanağı ve görevleri göremez).
    // meeting.Participants yüklü olmalı.
    public static bool CanSeeSummary(Meeting meeting, MeetingHistoryViewer viewer)
    {
        MeetingParticipant? me = meeting.Participants.FirstOrDefault(p => p.UserId == viewer.UserId);

        return meeting.Status == MeetingStatus.Ended
            && (CanSee(meeting, viewer, me) || me?.SummarySharedAt is not null);
    }

    // Davet edildi (reddettiyse de) ama odaya hiç girmedi: tutanaktaki "davet edildi, katılmadı" ile aynı kural
    public static bool IsAbsentInvitee(MeetingParticipant participant)
    {
        return participant.FirstJoinedAt is null && participant.InvitedById is not null;
    }

    // Tutanakta görevlerin BÜTÜN olaylarını (red ve gerekçesi, iptal istekleri...) görebilir mi?
    // Müdür, İK, departman yöneticisi (kendi departmanının toplantısında), toplantıyı açan ve son yönetici.
    // Diğerleri sadece görevlerin son hâlini ve KENDİ görevlerinin olaylarını görür (OwnEvents).
    public static bool CanSeeAllTaskEvents(Meeting meeting, MeetingHistoryViewer viewer)
    {
        return viewer.IsManager
            || viewer.IsHumanResources
            || meeting.CreatedById == viewer.UserId
            || meeting.OwnerId == viewer.UserId
            || IsManagedDepartmentMeeting(meeting, viewer);
    }

    // Kişinin kendi görevinde görebildiği olaylar: görev ona verildiği andan sonrası.
    // Görev başkasından devraldıysa önceki kişinin reddi ve gerekçesi görünmez (son "başkasına verdi" olayından başlar).
    public static IReadOnlyList<WorkTaskHistoryRow> OwnEvents(IReadOnlyList<WorkTaskHistoryRow> events)
    {
        int start = 0;
        for (int i = 0; i < events.Count; i++)
        {
            if (events[i].Action == WorkTaskAction.Reassigned)
            {
                start = i;
            }
        }

        return events.Skip(start).ToList();
    }

    // Excel ve tablo: müdür, İK ve departman yöneticisi (çalışanın listesi, tutanağı ve PDF'i var, Excel'i yok)
    public static bool CanExport(MeetingHistoryViewer viewer)
    {
        return viewer.IsManager || viewer.IsHumanResources || viewer.ManagedDepartmentId is not null;
    }

    // Liste sorgusunun kapsamı (CanSee'nin SQL karşılığı için)
    public static MeetingHistoryScope ToScope(MeetingHistoryViewer viewer)
    {
        return new MeetingHistoryScope(
            viewer.UserId,
            SeesAll: viewer.IsManager || viewer.IsHumanResources,
            IncludesSecret: viewer.IsManager,
            viewer.ManagedDepartmentId);
    }

    private static bool IsManagedDepartmentMeeting(Meeting meeting, MeetingHistoryViewer viewer)
    {
        return meeting.Type == MeetingType.Department
            && viewer.ManagedDepartmentId is not null
            && meeting.DepartmentId == viewer.ManagedDepartmentId;
    }
}