using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Meetings.Helpers;

// Kişinin odaya bağlanma / ayrılma kaydı TEK yerde: webhook da, toplantıyı bitiren kod da bunu kullanır.
// İki metot da "bir şey değişti mi?" döndürür: aynı olay iki kez gelirse (webhook tekrarı) ikinci kez sayılmaz.
public static class MeetingConnections
{
    public static bool MarkJoined(MeetingParticipant participant, DateTime occurredAt)
    {
        if (participant.IsConnected)
        {
            return false;
        }

        participant.IsConnected = true;
        participant.FirstJoinedAt ??= occurredAt;
        participant.LastJoinedAt = occurredAt;
        return true;
    }

    // Bağlı kaldığı süre toplama eklenir (raporlar)
    public static bool MarkLeft(MeetingParticipant participant, DateTime occurredAt)
    {
        if (!participant.IsConnected)
        {
            return false;
        }

        participant.IsConnected = false;
        participant.LastLeftAt = occurredAt;

        if (participant.LastJoinedAt is not null && occurredAt > participant.LastJoinedAt.Value)
        {
            participant.ConnectedSeconds += (int)(occurredAt - participant.LastJoinedAt.Value).TotalSeconds;
        }

        return true;
    }
}