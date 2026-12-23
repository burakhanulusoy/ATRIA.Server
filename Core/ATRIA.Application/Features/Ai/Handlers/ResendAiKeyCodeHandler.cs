using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Ai.Handlers;

public class ResendAiKeyCodeHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    PendingAiKeys pendingKeys,
    AiKeyCodeSender codeSender) : IRequestHandler<ResendAiKeyCodeCommand, BaseResult<CodeSentResult>>
{
    public async Task<BaseResult<CodeSentResult>> Handle(ResendAiKeyCodeCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<CodeSentResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        if (pendingKeys.Get(user.Id, DateTime.UtcNow) is null)
        {
            return BaseResult<CodeSentResult>.Fail(AiTexts.PendingKeyExpired);
        }

        return await codeSender.SendAsync(user, cancellationToken);
    }
}