using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

public class CreateDepartmentCommandHandler(
    IRepository<Department> departmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CreateDepartmentCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<Guid>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Kat: en üst katın bir üstü. Hiç departman yoksa 1. kat (zemin kat Lobi).
        // Şirket ve soft delete filtreleri otomatik: silinmiş departmanların katları sayılmaz, yeniden kullanılabilir.
        var departments = await departmentRepository.GetAllAsync();
        int nextFloor = 1;
        if (departments.Count > 0)
        {
            nextFloor = departments.Max(d => d.Floor) + 1;
        }

        Department department = mapper.Map<Department>(request);
        department.CompanyId = companyId.Value;
        department.Floor = nextFloor;

        // İki kişi aynı anda departman eklerse ikisi de aynı katı hesaplayabilir. O durumda veritabanındaki
        // (CompanyId, Floor) tekil indeksi ikincisini reddeder, GlobalExceptionHandler 409 döner. Veri bozulmaz.
        departmentRepository.Add(department);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<Guid>.Success(department.Id);
    }
}