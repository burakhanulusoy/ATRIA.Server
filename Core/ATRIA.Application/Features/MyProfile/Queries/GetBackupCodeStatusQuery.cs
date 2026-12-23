using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Queries;

// Uygulama sahibinin hesap ayarlarındaki "Yedek kodlar" kartı
public record GetBackupCodeStatusQuery : IRequest<BaseResult<BackupCodeStatus>>;