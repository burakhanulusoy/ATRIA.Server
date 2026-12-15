using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "KVKK aydınlatma metnini okudum, onaylıyorum." Gövdesi yok: kimin onayladığını token'dan biliyoruz;
// onaylanan sürüm her zaman güncel sürümdür (KvkkNotice.CurrentVersion).

public record AcceptKvkkCommand : IRequest<BaseResult<LoginResult>>;