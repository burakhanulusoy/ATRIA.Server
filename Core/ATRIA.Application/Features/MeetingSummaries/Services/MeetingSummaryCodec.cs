using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.MeetingSummaries.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ATRIA.Application.Features.MeetingSummaries.Services;

// Özetin içeriği ile veritabanındaki şifreli metin arasındaki çeviri. Şifre toplantıya bağlıdır:
// başka bir toplantının satırına kopyalansa çözülmez.
public class MeetingSummaryCodec(IMessageEncryptor encryptor)
{
    // Enum'lar adıyla yazılır: sıraları değişse de eski özetler doğru okunur
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string Write(MeetingSummaryContent content, Guid meetingId)
    {
        return encryptor.Encrypt(JsonSerializer.Serialize(content, JsonOptions), meetingId);
    }

    public MeetingSummaryContent Read(string encryptedContent, Guid meetingId)
    {
        return JsonSerializer.Deserialize<MeetingSummaryContent>(encryptor.Decrypt(encryptedContent, meetingId), JsonOptions)!;
    }
}