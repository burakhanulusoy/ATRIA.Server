using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

public record DeleteHolidayCommand(Guid Id) : IRequest<BaseResult<bool>>;