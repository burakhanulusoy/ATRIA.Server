using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Commands;

// Müdür, İK'nın yazdığı ve 24 saat sonra geçerli olacak numarayı iptal eder. Şu anki numarası kalır.
public record CancelPendingPhoneChangeCommand : IRequest<BaseResult<bool>>;