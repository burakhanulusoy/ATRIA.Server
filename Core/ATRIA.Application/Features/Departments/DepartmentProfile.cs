using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Application.Features.Departments.Results;
using ATRIA.Application.Mappings;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.Departments;

// Departman özelliğinin bütün eşlemeleri.
// AutoMapper uygulama açılırken Profile'dan türeyen sınıfları bulur (ServiceRegistration'da AddAutoMapper(..., assembly))
// ve constructor'daki eşlemeleri öğrenir.
public class DepartmentProfile : Profile
{
    public DepartmentProfile()
    {
        // AppUser → DepartmentMemberResult
        // Alan adları aynı (Id, FullName, Title, ProfilePhotoUrl), ek ayar gerekmiyor; AutoMapper adlardan eşler.
        // FullName AppUser'da hesaplanan bir property; AutoMapper onu da normal alan gibi okur.
        CreateMap<AppUser, DepartmentMemberResult>()
            // Yol -> 2 saatlik imzalı adres. Adlar artık farklı (Path / Url) olduğu için kendiliğinden eşlenmez.
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));

        // Department → DepartmentResult
        CreateMap<Department, DepartmentResult>()
            // UserCount entity'de yok: Users listesinin eleman sayısından hesaplanıyor.
            .ForMember(dest => dest.UserCount, opt => opt.MapFrom(src => src.Users.Count))
            // Result'taki adı "Members", entity'deki adı "Users"; adlar farklı olduğu için elle söylüyoruz.
            .ForMember(dest => dest.Members, opt => opt.MapFrom(src => src.Users));
        // Manager → Manager: adlar ve tipler uyuşuyor (AppUser → DepartmentMemberResult eşlemesi yukarıda var),
        // AutoMapper kendisi eşler. Manager null ise Result'ta da null olur.

        // CreateDepartmentCommand → Department (yeni departman oluştururken)
        // Name, Floor, Capacity adları aynı. Id, CreatedAt, CompanyId command'da yok, eşlenmez:
        // Id'yi BaseEntity kendisi üretir, CreatedAt'i interceptor doldurur, CompanyId'yi handler verir.
        CreateMap<CreateDepartmentCommand, Department>();



        // UpdateDepartmentCommand → (VAR OLAN) Department
        // Handler'da mapper.Map(request, department) diyeceğiz: yeni nesne üretmez,
        // isteğin alanlarını (Name, Capacity) mevcut departmanın üzerine yazar.
        // Id'yi bilerek yok sayıyoruz (Ignore): kaydın kimliği asla istekten gelen değerle değiştirilmemeli.
        CreateMap<UpdateDepartmentCommand, Department>()
            .ForMember(dest => dest.Id, opt => opt.Ignore());





    }
}