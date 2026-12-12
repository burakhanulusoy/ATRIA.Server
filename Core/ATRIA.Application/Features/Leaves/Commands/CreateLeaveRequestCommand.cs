using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Commands;

// Çalışanın yeni izin talebi. Belge 4. adımda ayrı bir istekle eklenecek.
public record CreateLeaveRequestCommand(
    LeaveType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    HalfDayPart? HalfDay,
    string? Reason) : IRequest<BaseResult<LeaveRequestResult>>;