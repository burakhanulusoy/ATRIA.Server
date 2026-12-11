using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Application.Features.Departments.Results;
using ATRIA.Application.Mappings;
using ATRIA.Domain.Entities;
using AutoMapper;

namespace ATRIA.Application.Features.Departments;

public class DepartmentProfile : Profile
{
    public DepartmentProfile()
    {
        // Üye kartı: fotoğraf yolu -> 2 saatlik imzalı adres
        CreateMap<AppUser, DepartmentMemberResult>()
            .ForMember(d => d.ProfilePhotoUrl, o => o.ConvertUsing<ProfilePhotoUrlConverter, string?>(s => s.ProfilePhotoPath));

        // Departman kartı. Users, handler'da sadece açık hesaplarla (aktif + ilk giriş bekleyen) yüklenir.
        // Sıra (tasarımdaki gibi): önce yönetici ("Yönetici" rozetiyle), sonra ada göre.
        // OrderByDescending(u => u.Id == s.ManagerId): true (1) false'tan (0) büyük, yani yönetici en üste çıkar.
        CreateMap<Department, DepartmentResult>()
            .ForMember(d => d.UserCount, o => o.MapFrom(s => s.Users.Count))
            .ForMember(d => d.Members, o => o.MapFrom(s => s.Users
                .OrderByDescending(u => u.Id == s.ManagerId)
                .ThenBy(u => u.FirstName)
                .ThenBy(u => u.LastName)));

        CreateMap<CreateDepartmentCommand, Department>();

        CreateMap<UpdateDepartmentCommand, Department>()
            .ForMember(d => d.Id, o => o.Ignore());
    }
}