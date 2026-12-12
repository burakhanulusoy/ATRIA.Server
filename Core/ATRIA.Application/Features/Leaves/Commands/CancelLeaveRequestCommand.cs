using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

// İzin talebini iptal eder. Kimin neyi iptal edebileceğine handler karar verir:
//   Talep sahibi: bekleyen talebi (geri çekme) ve onaylı ama başlamamış izni. Açıklama isteğe bağlı.
//   İK:           onaylı ve BAŞLAMIŞ izni. Gerekçe zorunlu.
public record CancelLeaveRequestCommand(
    Guid LeaveRequestId,
    string? Reason) : IRequest<BaseResult<LeaveRequestResult>>;