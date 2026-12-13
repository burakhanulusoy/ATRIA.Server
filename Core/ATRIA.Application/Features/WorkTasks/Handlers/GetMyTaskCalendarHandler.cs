using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

public class GetMyTaskCalendarHandler(
    IWorkTaskReadService taskReadService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetMyTaskCalendarQuery, BaseResult<MyTaskCalendarResult>>
{
    public async Task<BaseResult<MyTaskCalendarResult>> Handle(GetMyTaskCalendarQuery request, CancellationToken cancellationToken)
    {
        // Ayın ilk ve son günü (Şubat 28/29 dahil DaysInMonth hesaplar)
        var from = new DateOnly(request.Year, request.Month, 1);
        var to = new DateOnly(request.Year, request.Month, DateTime.DaysInMonth(request.Year, request.Month));

        var tasks = await taskReadService.GetUserTasksDueBetweenAsync(currentUser.UserId!.Value, from, to, cancellationToken);

        return BaseResult<MyTaskCalendarResult>.Success(new MyTaskCalendarResult
        {
            Year = request.Year,
            Month = request.Month,
            Tasks = mapper.Map<List<WorkTaskResult>>(tasks)
        });
    }
}