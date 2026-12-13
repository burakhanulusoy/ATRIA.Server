namespace ATRIA.Application.Features.Meetings.Helpers;

// Toplantının LiveKit'teki oda adı: "meeting-" + Id (tiresiz). Ayrı bir sütun tutmuyoruz; Id'den türetilir.
// Webhook'lar odayı adıyla bildirir; buradan geri toplantı Id'sine çevrilir.
public static class MeetingRoomNames
{
    private const string Prefix = "meeting-";

    public static string For(Guid meetingId)
    {
        return Prefix + meetingId.ToString("N");
    }

    // Bizim toplantı odamız değilse (örneğin eski "dev-..." test odası) false
    public static bool TryParse(string? roomName, out Guid meetingId)
    {
        meetingId = Guid.Empty;
        if (string.IsNullOrEmpty(roomName) || !roomName.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        return Guid.TryParseExact(roomName[Prefix.Length..], "N", out meetingId);
    }
}