namespace ATRIA.Application.Features.Calls.Helpers;

// Aramanın LiveKit'teki oda adı: "call-" + Id (tiresiz). Toplantı odalarından ("meeting-") ayrı: toplantının webhook
// işleyicisi bu odaları tanımaz ve yok sayar.
public static class CallRoomNames
{
    private const string Prefix = "call-";

    public static string For(Guid callId)
    {
        return Prefix + callId.ToString("N");
    }

    public static bool TryParse(string? roomName, out Guid callId)
    {
        callId = Guid.Empty;
        if (string.IsNullOrEmpty(roomName) || !roomName.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        return Guid.TryParseExact(roomName[Prefix.Length..], "N", out callId);
    }
}