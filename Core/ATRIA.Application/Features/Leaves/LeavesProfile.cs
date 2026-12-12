using ATRIA.Application.Features.Leaves.Results;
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
    }
}