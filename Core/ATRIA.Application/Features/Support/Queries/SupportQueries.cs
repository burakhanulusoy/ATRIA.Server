using ATRIA.Application.Base;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Features.Support.Results;
using MediatR;

namespace ATRIA.Application.Features.Support.Queries;

// Müdür ve İK: GET /api/support/tickets?filter=&search=&page=   (filter: All, Open, Resolved)
public record GetSupportTicketsQuery(SupportListFilter? Filter, string? Search, int? Page) : IRequest<BaseResult<SupportTicketListResult>>;

// Müdür ve İK: GET /api/support/tickets/{id}
public record GetSupportTicketQuery(Guid TicketId) : IRequest<BaseResult<SupportTicketDetailResult>>;

// Uygulama sahibi: GET /api/admin/support/tickets?filter=&search=&page=   (filter: All, WaitingForAtria, WaitingForCustomer, Resolved)
public record GetSupportAdminTicketsQuery(SupportListFilter? Filter, string? Search, int? Page) : IRequest<BaseResult<SupportAdminListResult>>;

// Uygulama sahibi: GET /api/admin/support/tickets/{id}
public record GetSupportAdminTicketQuery(Guid TicketId) : IRequest<BaseResult<SupportAdminTicketResult>>;