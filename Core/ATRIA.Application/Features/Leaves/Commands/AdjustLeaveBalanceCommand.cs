using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

// İK'nın yıllık izin bakiyesine tek seferlik, gerekçeli düzeltmesi. Sadece o yıla yazılır; yıllık hakkı değiştirmez.
// Örnekler: +12 "Eski sistemden açılış bakiyesi" | +2 "Yıl sonu ödülü" | -3 "Mart'ta kâğıt formla kullanılan izin"
public record AdjustLeaveBalanceCommand(
    Guid UserId,
    int Year,
    decimal Days,
    string Reason) : IRequest<BaseResult<LeaveBalanceResult>>;