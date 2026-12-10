using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Domain.Entities;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

// CreateDepartmentCommand geldiğinde çalışır. Validator'dan geçtiyse buraya gelinir; yani ad, kapasite
// ve kat kuralları zaten kontrol edilmiş durumda.
public class CreateDepartmentCommandHandler(
    IRepository<Department> repository,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateDepartmentCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        // Departman bir şirkete ait olmak zorunda. Şirketi olmayan biri (uygulama sahibi) buraya gelirse reddet.
        // (Endpoint'te zaten sadece müdür ve İK'ya izin vereceğiz; bu ek bir güvenlik kontrolü.)

        Guid? companyId = currentUser.CompanyId;
        if (companyId == null)
        {
            return BaseResult<Guid>.Forbidden("Bu işlem için bir şirkete bağlı olmalısın.");
        }

        // Command'ı entity'ye çevir: Name, Floor, Capacity dolar; Id'yi BaseEntity kendisi üretir (Guid v7).
        var department = mapper.Map<Department>(request);

        // ÖNEMLİ: Şirket filtresi sadece OKURKEN çalışır. Yeni kayıtta şirketi biz veriyoruz.
        // Değeri Angular'dan değil, TOKEN'dan alıyoruz: kullanıcı tarayıcıda isteği değiştirip
        // başka şirketin Id'sini gönderse bile işe yaramaz.
        department.CompanyId = companyId.Value;

        repository.Add(department);                            // not al (veritabanına gitmez)
        await unitOfWork.SaveChangesAsync(cancellationToken);  // yaz (interceptor CreatedAt'i doldurur)

        // Yeni departmanın Id'sini dön. Id kaydetmeden önce belliydi (Guid v7'nin bir faydası daha).
        return BaseResult<Guid>.Success(department.Id);
    }
}