using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

public record AddTurkeyHolidaysCommand(int Year) : IRequest<BaseResult<AddedHolidaysResult>>;