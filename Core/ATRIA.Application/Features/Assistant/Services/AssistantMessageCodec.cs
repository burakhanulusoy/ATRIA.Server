using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ATRIA.Application.Features.Assistant.Services;

// İçerik ile veritabanı satırı arasındaki çeviri: JSON + şifreleme.
// Şifreli metin kişiye bağlanır (IMessageEncryptor'ın sohbet Id'si yerine kişi Id'si): başkasının satırına kopyalansa çözülmez.
public class AssistantMessageCodec(IMessageEncryptor encryptor)
{
    // Enum'lar adıyla yazılır: sıraları değişse de eski mesajlar doğru okunur
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public AssistantMessage Create(Guid companyId, Guid userId, AssistantMessageKind kind, AssistantContent content)
    {
        return new AssistantMessage
        {
            CompanyId = companyId,
            UserId = userId,
            Kind = kind,
            Content = Write(content, userId)
        };
    }

    public string Write(AssistantContent content, Guid userId)
    {
        return encryptor.Encrypt(JsonSerializer.Serialize(content, JsonOptions), userId);
    }

    public AssistantContent Read(AssistantMessage message)
    {
        return JsonSerializer.Deserialize<AssistantContent>(encryptor.Decrypt(message.Content, message.UserId), JsonOptions)!;
    }

    // rating: kişinin bu cevaba verdiği oy
    public AssistantMessageResult ToResult(AssistantMessage message, AssistantRating? rating = null)
    {
        AssistantContent content = Read(message);

        return new AssistantMessageResult(
            message.Id,
            message.Sequence,
            message.Kind,
            content.Title,
            content.Text,
            content.Lines ?? [],
            content.Action,
            content.Sources ?? [],
            content.Suggestion,
            content.Draft,
            content.Note,
            content.CanRate,
            rating,
            message.CreatedAt,
            message.ReadAt is not null);
    }
}