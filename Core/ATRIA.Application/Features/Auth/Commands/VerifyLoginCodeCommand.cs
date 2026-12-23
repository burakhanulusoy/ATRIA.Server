using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Results;
using MediatR;

namespace ATRIA.Application.Features.Auth.Commands;

// Girişin 2. adımı: giriş bileti (1. adımın cevabı) ve telefona ya da e-postaya gelen kod.
// TrustDevice: "Bu cihaza 30 gün güven" kutusu (gönderilmezse kapalı sayılır).
public record VerifyLoginCodeCommand(string LoginTicket, string Code, bool TrustDevice = false) : IRequest<BaseResult<LoginResult>>;