using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Toplantı yetki kuralları TEK yerde: kim açar, kim görür, kim istek gönderir, kim kabul eder, kim davet eder, kim yönetir.
// Handler'lar ve okuma sorgusu bu kurallara uyar (sorgudaki SQL karşılığı MeetingReadService'te, aynı kural).
public static class MeetingPolicy
{
    // Açma kuralı. null = açabilir; değilse kullanıcıya gösterilecek gerekçe.
    //   Departman toplantısı: herkes, KENDİ departmanında (departmanı olmayan açamaz)
    //   Şirket geneli: müdür ve departman yöneticisi
    //   Gizli: sadece müdür
    public static string? WhyCannotStart(MeetingType type, MeetingViewer viewer)
    {
        switch (type)
        {
            case MeetingType.Department:
                if (viewer.DepartmentId is null)
                {
                    return "Departman toplantısı açmak için bir departmanda olmalısınız. Şirket geneli ya da gizli toplantı açabilirsiniz.";
                }
                return null;

            case MeetingType.Company:
                if (!viewer.IsManager && !viewer.IsDepartmentManager)
                {
                    return "Şirket geneli toplantıyı müdür ve departman yöneticileri açabilir.";
                }
                return null;

            case MeetingType.Secret:
                if (!viewer.IsManager)
                {
                    return "Gizli toplantıyı sadece müdür açabilir.";
                }
                return null;

            default:
                return "Toplantı türü geçersiz.";
        }
    }

    // Görebilir mi (süren toplantılar listesi, toplantı sayfası)?
    //   Şirket geneli: herkes
    //   Departman: o departmanın kişileri, müdür, davetliler (ve istek gönderenler)
    //   Gizli: sadece davetliler ve içeri alınanlar
    public static bool CanSee(Meeting meeting, MeetingViewer viewer, MeetingParticipant? myParticipant)
    {
        bool isInvitedOrIn = myParticipant is not null
            && (myParticipant.Status == MeetingParticipantStatus.Invited || myParticipant.Status == MeetingParticipantStatus.Admitted);

        switch (meeting.Type)
        {
            case MeetingType.Company:
                return true;

            case MeetingType.Department:
                bool hasRequested = myParticipant is not null && myParticipant.Status == MeetingParticipantStatus.Requested;
                return meeting.DepartmentId == viewer.DepartmentId || viewer.IsManager || isInvitedOrIn || hasRequested;

            case MeetingType.Secret:
                return isInvitedOrIn;

            default:
                return false;
        }
    }

    // Davetsiz biri katılma isteği gönderebilir mi? Gizli toplantıya istek gönderilemez.
    public static bool CanRequestToJoin(Meeting meeting)
    {
        return meeting.Type != MeetingType.Secret;
    }

    // Bekleme odasındakileri kabul/red edebilir mi?
    //   Toplantının yöneticisi her zaman
    //   Departman toplantısında o departmanın yöneticisi, TOPLANTIDAYSA (odaya bağlıysa)
    public static bool CanAdmit(Meeting meeting, MeetingViewer viewer, Guid? departmentManagerId, MeetingParticipant? myParticipant)
    {
        if (meeting.OwnerId == viewer.UserId)
        {
            return true;
        }

        return meeting.Type == MeetingType.Department
            && departmentManagerId == viewer.UserId
            && myParticipant is not null
            && myParticipant.IsConnected;
    }

    // Davet edebilir mi? Sadece toplantının yöneticisi.
    public static bool CanInvite(Meeting meeting, MeetingViewer viewer)
    {
        return CanManage(meeting, viewer);
    }

    // Toplantıyı yönetebilir mi (sessize alma, çıkarma, yöneticiliği devretme, kapasite, herkes için bitirme)?
    // Sadece toplantının ŞU ANKİ yöneticisi (açan kişi devrettiyse artık o değil).
    public static bool CanManage(Meeting meeting, MeetingViewer viewer)
    {
        return meeting.OwnerId == viewer.UserId;
    }
}