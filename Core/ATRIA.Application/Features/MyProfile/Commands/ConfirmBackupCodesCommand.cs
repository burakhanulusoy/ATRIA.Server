using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// "Kodları güvenli bir yere kaydettim": ekrandaki takım geçerli olur, eski takım iptal edilir.
public record ConfirmBackupCodesCommand(Guid BatchId) : IRequest<BaseResult<bool>>;