using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// "Tüm taleplerim": giriş yapan kişinin talepleri, sayfa sayfa (10'ar). Filtreler boşsa hepsi.
public record GetMyLeavesQuery(int? Year, LeaveType? Type, LeaveStatus? Status, int? Page) : IRequest<BaseResult<PagedResult<LeaveRequestResult>>>;
