using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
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
                       .ForMember(d => d.IsOverdue, o => o.MapFrom(s => WorkTaskRules.IsOverdue(s.Status, s.DueDate, AppTimeZone.TodayInTurkey())))
            .ForMember(d => d.MeetingTitle, o => o.MapFrom(s => s.Meeting != null ? s.Meeting.Title : null));   // Sorgu Meeting'i yüklemeli

        // Onay bekleyenler ve ekibin görevleri: sorgu satırından ekrana
        CreateMap<TaskApprovalRow, TaskApprovalResult>()
            .ForMember(d => d.AssigneeName, o => o.MapFrom(s => s.AssigneeFirstName + " " + s.AssigneeLastName))
            .ForMember(d => d.CompletedLate, o => o.MapFrom(s => WorkTaskRules.CompletedLate(s.CompletedAt, s.DueDate)));

        CreateMap<TeamTaskRow, TeamTaskResult>()
            .ForMember(d => d.AssigneeName, o => o.MapFrom(s => s.AssigneeFirstName + " " + s.AssigneeLastName))
            .ForMember(d => d.IsOverdue, o => o.MapFrom(s => WorkTaskRules.IsOverdue(s.Status, s.DueDate, AppTimeZone.TodayInTurkey())))
            .ForMember(d => d.CompletedLate, o => o.MapFrom(s => WorkTaskRules.CompletedLate(s.CompletedAt, s.DueDate)));
    }
}