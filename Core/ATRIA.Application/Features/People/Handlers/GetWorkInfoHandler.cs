using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

// İş bilgileri sayfası: departman, ünvan, rol, sözleşme ve yıllık izin hakkı + işlemi yapanın verebileceği roller
public class GetWorkInfoHandler(
    UserManager<AppUser> userManager,
    IRepository<Department> departmentRepository,
    IRepository<EmployeeProfile> profileRepository,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetWorkInfoQuery, BaseResult<WorkInfoResult>>
{
    public async Task<BaseResult<WorkInfoResult>> Handle(GetWorkInfoQuery request, CancellationToken cancellationToken)
    {
        // Kişi bu şirketin mi? (AppUser'da şirket filtresi yok, elle kontrol)
        AppUser? user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<WorkInfoResult>.NotFound("Kişi bulunamadı.");
        }

        // Kullanıcıdan (departman, ünvan) ve profilden (sözleşme, izin) aynı sonuca doldur
        WorkInfoResult result = mapper.Map<WorkInfoResult>(user);

        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);
        if (profile is not null)
        {
            mapper.Map(profile, result);
        }

        if (user.DepartmentId is not null)
        {
            Department? department = await departmentRepository.GetByIdAsync(user.DepartmentId.Value);
            result.DepartmentName = department?.Name;
        }

        // Taslağa henüz rol verilmediyse null
        IList<string> roles = await userManager.GetRolesAsync(user);
        result.Role = roles.FirstOrDefault();

        // İşlemi yapanın verebileceği roller: İK rolünü sadece müdür verir
        if (currentUser.IsInRole(RoleNames.Manager))
        {
            result.AssignableRoles = [RoleNames.Employee, RoleNames.DepartmentManager, RoleNames.HumanResources];
        }
        else
        {
            result.AssignableRoles = [RoleNames.Employee, RoleNames.DepartmentManager];
        }

        return BaseResult<WorkInfoResult>.Success(result);
    }
}