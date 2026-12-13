using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Mappings;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.Leaves.Mappings;

public class LeavesProfile : Profile
{
    public LeavesProfile()
    {
        // Belge yolu dışarı verilmez; sadece belge var mı bilgisi
        CreateMap<LeaveRequest, LeaveRequestResult>()
            .ForMember(d => d.HasDocument, o => o.MapFrom(s => s.DocumentStorageKey != null));


        // (YENİ) Liste satırı → talep kartı (alan adları aynı, HasDocument satırda zaten hazır)
        CreateMap<LeaveRow, LeaveRequestResult>();

        // (YENİ) Liste satırı → "İzin onayları" sol listesi (fotoğraf yolu → imzalı adres)
        CreateMap<LeaveRow, LeaveApprovalItemResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));

        // (YENİ) Takvim: satır (kişi) ve çubuk (izin). WaitingForMe handler'da hesaplanır.
        CreateMap<CalendarPersonRow, CalendarPersonResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));

        CreateMap<LeaveRow, CalendarLeaveResult>()
            .ForMember(d => d.WaitingForMe, o => o.Ignore());

        // (YENİ) Geçmiş satırı → adım (rol anahtarı → Türkçe ad)
        CreateMap<LeaveRequestHistory, LeaveStepResult>()
            .ForMember(d => d.ActorRoleName, o => o.MapFrom(s => DisplayNames.ForRole(s.ActorRole)));



        // (YENİ) Bakiye ayrıntısı: düzeltmeler ve hak değişiklikleri (rol anahtarı → Türkçe ad)
        CreateMap<LeaveBalanceAdjustment, LeaveBalanceAdjustmentResult>()
            .ForMember(d => d.AdjustedByRoleName, o => o.MapFrom(s => DisplayNames.ForRole(s.AdjustedByRole)));

        CreateMap<LeaveEntitlementChange, LeaveEntitlementChangeResult>()
            .ForMember(d => d.ChangedByRoleName, o => o.MapFrom(s => DisplayNames.ForRole(s.ChangedByRole)));

    }
}