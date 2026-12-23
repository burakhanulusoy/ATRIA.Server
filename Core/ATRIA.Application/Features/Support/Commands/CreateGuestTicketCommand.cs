using ATRIA.Application.Base;
using ATRIA.Application.Features.Support.Results;
using MediatR;

namespace ATRIA.Application.Features.Support.Commands;

// Giriş sayfasındaki "Destek" formu: POST /api/support/guest-tickets. Giriş YAPILMADAN gönderilir.
public record CreateGuestTicketCommand(
    string? CompanyCode,
    string FullName,
    string Email,
    string Message) : IRequest<BaseResult<SupportGuestCreatedResult>>;