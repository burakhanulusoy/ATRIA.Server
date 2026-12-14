using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Mappings;
using AutoMapper;

namespace ATRIA.Application.Features.Meetings.Mappings;

public class MeetingsProfile : Profile
{
    public MeetingsProfile()
    {
        // CanJoinDirectly ve CanRequest kurala bağlı: handler'da hesaplanır
        CreateMap<LiveMeetingRow, LiveMeetingResult>()
            .ForMember(d => d.OwnerName, o => o.MapFrom(s => s.OwnerFirstName + " " + s.OwnerLastName))
            .ForMember(d => d.CanJoinDirectly, o => o.Ignore())
            .ForMember(d => d.CanRequest, o => o.Ignore());

        // Fotoğraf yolu → imzalı adres (diğer modüllerle aynı dönüştürücü)
        CreateMap<MeetingParticipantRow, MeetingParticipantResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));



        CreateMap<MeetingMessageRow, MeetingMessageResult>()
            .ForMember(d => d.SenderName, o => o.MapFrom(s => s.SenderFirstName + " " + s.SenderLastName))
            .ForMember(d => d.SentAt, o => o.MapFrom(s => s.CreatedAt));


        // Geçmiş ve tutanak
        CreateMap<MeetingHistoryRow, MeetingHistoryItemResult>()
            .ForMember(d => d.CreatedByName, o => o.MapFrom(s => s.CreatedByFirstName + " " + s.CreatedByLastName))
            .ForMember(d => d.DurationMinutes, o => o.MapFrom(s => MeetingHistoryDates.DurationMinutes(s.StartedAt, s.EndedAt)));

        CreateMap<WorkTaskHistoryRow, MeetingMinutesEventResult>()
            .ForMember(d => d.OccurredAt, o => o.MapFrom(s => s.CreatedAt));

    }
}