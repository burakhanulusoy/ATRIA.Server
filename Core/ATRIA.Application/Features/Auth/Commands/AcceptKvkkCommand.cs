using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// "KVKK aydınlatma metnini okudum, onaylıyorum." Gövdesi yok: kimin onayladığını token'dan biliyoruz.
// Cevap: güncel durumla YENİ token (sonraki adım şifre belirleme olabilir).
public record AcceptKvkkCommand : IRequest<BaseResult<LoginResult>>;