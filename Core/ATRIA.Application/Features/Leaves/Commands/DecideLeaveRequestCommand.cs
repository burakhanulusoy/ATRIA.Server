using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

// Onaylayıcının kararı. İki endpoint (approve, reject) aynı komutu gönderir; fark sadece Approve.
// Neden tek komut? Onay ve ret aynı yoldan geçer (talebi bul, yetkiyi kontrol et, geçmişe yaz, bildir);
// iki ayrı handler olsaydı bu adımlar iki yerde tekrar yazılırdı.
//   Approve = true  → Note isteğe bağlı onay notu
//   Approve = false → Note zorunlu ret gerekçesi
public record DecideLeaveRequestCommand(
    Guid LeaveRequestId,
    bool Approve,
    string? Note) : IRequest<BaseResult<LeaveRequestResult>>;