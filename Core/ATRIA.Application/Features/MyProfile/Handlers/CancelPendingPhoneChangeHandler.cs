using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// Sadece kişinin KENDİ bekleyen numarası. Zamanlanmış iş yine çalışır ama bekleyen numara bulamaz, bir şey yapmaz.
public class CancelPendingPhoneChangeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    IAuditLog auditLog) : IRequestHandler<CancelPendingPhoneChangeCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(CancelPendingPhoneChangeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<bool>.Unauthorized("Oturumun sona erdi. Lütfen tekrar giriş yap.");
        }

        if (user.PendingPhoneNumber is null)
        {
            return BaseResult<bool>.NotFound("Bekleyen bir telefon değişikliği yok.");
        }

        user.ClearPendingPhone();

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.PhoneChangeCancelled,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            Summary = "Hesap sahibi iptal etti"
        }, cancellationToken);

        IdentityResult saved = await userManager.UpdateAsync(user);
        return saved.Succeeded ? BaseResult<bool>.Success(true) : BaseResult<bool>.Fail(saved.Errors);
    }
}