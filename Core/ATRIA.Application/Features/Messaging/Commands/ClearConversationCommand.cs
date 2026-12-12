using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

// Sadece özel sohbet, sadece kendi ekranından.
// HideFromList = false: "Sohbeti temizle" (mesajlar gider, sohbet listede kalır)
// HideFromList = true : "Sohbeti sil" (temizle + listeden kalk; yeni mesaj gelince geri döner)
public record ClearConversationCommand(Guid ConversationId, bool HideFromList) : IRequest<BaseResult<bool>>;