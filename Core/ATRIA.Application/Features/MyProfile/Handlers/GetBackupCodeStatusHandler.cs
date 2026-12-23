using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Queries;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Handlers;

public class GetBackupCodeStatusHandler(
    BackupCodeService backupCodes,
    ICurrentUserService currentUser) : IRequestHandler<GetBackupCodeStatusQuery, BaseResult<BackupCodeStatus>>
{
    public async Task<BaseResult<BackupCodeStatus>> Handle(GetBackupCodeStatusQuery request, CancellationToken cancellationToken)
    {
        BackupCodeStatus status = await backupCodes.GetStatusAsync(currentUser.UserId!.Value, cancellationToken);
        return BaseResult<BackupCodeStatus>.Success(status);
    }
}