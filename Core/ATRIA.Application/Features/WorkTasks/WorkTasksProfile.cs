using ATRIA.Application.Constants;
using ATRIA.Application.Features.WorkTasks.Helpers;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.WorkTasks.Mappings;

public class WorkTasksProfile : Profile
{
    public WorkTasksProfile()
    {
        // Gecikti bilgisi her eşlemede o günün tarihine göre hesaplanır
        CreateMap<WorkTask, WorkTaskResult>()
            .ForMember(d => d.IsOverdue, o => o.MapFrom(s => WorkTaskRules.IsOverdue(s.Status, s.DueDate, AppTimeZone.TodayInTurkey())));
    }
}