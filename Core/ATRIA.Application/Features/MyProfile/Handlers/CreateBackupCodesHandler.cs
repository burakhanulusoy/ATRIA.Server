using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Helpers;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MyProfile.Handlers;

// İlk yedek kodlar. Geçerli takım varsa (kodların hepsi kullanılmış olsa bile) 409: yenilemek şifre ve SMS kodu ister.
// "Kaydettim" denmeden sayfa kapanırsa tekrar çağrılır; önceki kodlar iptal olur, 10 yenisi döner.
public class CreateBackupCodesHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    BackupCodeService backupCodes,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateBackupCodesCommand, BaseResult<NewBackupCodesResult>>
{
    public async Task<BaseResult<NewBackupCodesResult>> Handle(CreateBackupCodesCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        if (user is null)
        {
            return BaseResult<NewBackupCodesResult>.Unauthorized(BackupCodeMessages.SessionExpired);
        }

        BackupCodeStatus status = await backupCodes.GetStatusAsync(user.Id, cancellationToken);
        if (!status.RequiresSetup)
        {
            return BaseResult<NewBackupCodesResult>.Conflict(BackupCodeMessages.AlreadyCreated);
        }

        NewBackupCodes created = await backupCodes.CreateAsync(user, DateTime.UtcNow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<NewBackupCodesResult>.Success(new NewBackupCodesResult(created.BatchId, created.Codes));
    }
}