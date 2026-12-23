using ATRIA.Application.Base;
using ATRIA.Application.Features.Support.Results;
using MediatR;

namespace ATRIA.Application.Features.Support.Queries;

// Menüdeki sayılar

// Müdür ve İK: GET /api/support/tickets/unread-count
public record GetSupportUnreadCountQuery : IRequest<BaseResult<SupportUnreadCountResult>>;

// Uygulama sahibi: GET /api/admin/support/tickets/waiting-count
public record GetSupportWaitingCountQuery : IRequest<BaseResult<SupportWaitingCountResult>>;