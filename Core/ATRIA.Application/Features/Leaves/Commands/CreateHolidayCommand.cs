using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

public record CreateHolidayCommand(DateOnly Date, string Name, bool IsHalfDay) : IRequest<BaseResult<HolidayResult>>;










