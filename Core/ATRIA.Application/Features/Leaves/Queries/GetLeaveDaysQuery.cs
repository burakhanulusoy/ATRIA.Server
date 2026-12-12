using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// Ön hesap: talep göndermeden önce "kaç iş günü?"
public record GetLeaveDaysQuery(DateOnly StartDate, DateOnly EndDate, HalfDayPart? HalfDay) : IRequest<BaseResult<LeaveDaysResult>>;