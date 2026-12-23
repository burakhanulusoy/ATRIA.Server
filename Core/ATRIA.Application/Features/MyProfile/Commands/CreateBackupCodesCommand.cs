using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Uygulama sahibinin İLK yedek kodları (ilk kodlu girişten sonraki ekran). Kodlar "Kaydettim" denene kadar geçersizdir.
public record CreateBackupCodesCommand : IRequest<BaseResult<NewBackupCodesResult>>;