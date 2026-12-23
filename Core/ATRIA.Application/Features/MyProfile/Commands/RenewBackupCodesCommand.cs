using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Yedek kodları yenile, 2. adım: telefona gelen kod doğruysa 10 yeni kod döner.
public record RenewBackupCodesCommand(string Code) : IRequest<BaseResult<NewBackupCodesResult>>;