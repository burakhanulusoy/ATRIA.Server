using ATRIA.Application.Features.Office.Results;
using ATRIA.Application.Mappings;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.Office;

public class OfficeProfile : Profile
{
    public OfficeProfile()
    {
        // Status ve IsManager handler'da hesaplanır (canlı bilgi ve departman gerekir)
        CreateMap<AppUser, OfficePersonResult>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FirstName + " " + s.LastName))
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath))
            .ForMember(d => d.Status, o => o.Ignore())
            .ForMember(d => d.IsManager, o => o.Ignore());
    }
}