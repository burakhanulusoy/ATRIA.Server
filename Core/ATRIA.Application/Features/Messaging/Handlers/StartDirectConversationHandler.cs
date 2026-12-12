using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Messaging.Handlers;

public class StartDirectConversationHandler(
    UserManager<AppUser> userManager,
    IRepository<Conversation> conversationRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<StartDirectConversationCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(StartDirectConversationCommand request, CancellationToken cancellationToken)
    {
        MessagingViewer? viewer = await MessagingViewer.LoadAsync(userManager, currentUser);
        if (viewer is null)
        {
            return BaseResult<Guid>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        if (request.UserId == viewer.UserId)
        {
            return BaseResult<Guid>.Fail("UserId", "Kendinizle sohbet başlatamazsınız.", ErrorType.Validation);
        }

        // Karşı taraf: aynı şirkette ve açık hesap (AppUser'da şirket filtresi yok, elle kontrol)
        AppUser? other = await userManager.FindByIdAsync(request.UserId.ToString());
        if (other is null || other.CompanyId != viewer.CompanyId
            || (other.Status != AccountStatus.Active && other.Status != AccountStatus.PendingFirstLogin))
        {
            return BaseResult<Guid>.NotFound("Kişi bulunamadı.");
        }

        string directKey = DirectKey.For(viewer.UserId, other.Id);

        // Varsa onu aç. Kişi daha önce "sildiyse" listesine geri gelir.
        Conversation? existing = await conversationRepository.GetFirstAsync(c => c.DirectKey == directKey, c => c.Members);
        if (existing is not null)
        {
            ConversationMember? me = existing.Members.FirstOrDefault(m => m.UserId == viewer.UserId);
            if (me is not null && me.IsHidden)
            {
                me.IsHidden = false;
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return BaseResult<Guid>.Success(existing.Id);
        }

        // Yoksa oluştur: sohbet + iki üye, tek kayıtta.
        // İkisi aynı anda başlatmaya çalışırsa veritabanındaki tekil anahtar (DirectKey) ikinciyi reddeder (409).
        var conversation = new Conversation
        {
            CompanyId = viewer.CompanyId,
            Type = ConversationType.Direct,
            DirectKey = directKey,
            Members =
            [
                new ConversationMember { CompanyId = viewer.CompanyId, UserId = viewer.UserId },
                new ConversationMember { CompanyId = viewer.CompanyId, UserId = other.Id }
            ]
        };

        conversationRepository.Add(conversation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<Guid>.Success(conversation.Id);
    }
}