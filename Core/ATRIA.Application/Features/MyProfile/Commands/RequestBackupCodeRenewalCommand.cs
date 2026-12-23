using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Yedek kodları yenile, 1. adım: şifre doğruysa kayıtlı telefona kod gider.
public record RequestBackupCodeRenewalCommand(string CurrentPassword) : IRequest<BaseResult<CodeSentResult>>;