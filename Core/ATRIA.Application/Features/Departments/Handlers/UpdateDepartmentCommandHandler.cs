using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

public class UpdateDepartmentCommandHandler(
    IRepository<Department> repository,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IRepository<Conversation> conversationRepository)
    : IRequestHandler<UpdateDepartmentCommand, BaseResult<object>>
{
    public async Task<BaseResult<object>> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        // 1) Departmanı, kapasiteye sayılan kişileriyle (Aktif + İlk giriş bekleniyor) birlikte getir.
        //    Şirket filtresi otomatik: başka şirketin departman Id'si gönderilse bile bulunamaz.
        var department = await repository.GetByIdAsync(
            request.Id,
            d => d.Users.Where(u => u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin));

        if (department == null)
        {
            return BaseResult<object>.NotFound("Departman bulunamadı.");
        }

        // 2) KURAL: Kapasite, departmandaki kişi sayısının altına düşürülemez.
        //    PropertyName "Capacity": Angular hatayı kapasite kutusunun altında gösterebilsin.
        int memberCount = department.Users.Count;
        if (request.Capacity < memberCount)
        {
            return BaseResult<object>.Fail("Capacity",
                $"Kapasite, departmandaki kişi sayısının ({memberCount}) altına düşürülemez.");
        }

        // 3) İstekteki Name ve Capacity'yi mevcut departmanın üzerine yaz (Id hariç, profilde Ignore ettik).
        mapper.Map(request, department);

        repository.Update(department);
        // Departmanın adı değiştiyse kanalın adı ve açıklaması da değişir ("#pazarlama-kati" -> "#pazarlama-ve-iletisim-kati")
        Conversation? channel = await conversationRepository.GetFirstAsync(c =>
            c.DepartmentId == department.Id && c.Type == ConversationType.DepartmentChannel);
        if (channel is not null)
        {
            channel.Name = ChannelNames.ForDepartment(department.Name);
            channel.Description = ChannelNames.DescriptionForDepartment(department.Name);
        }

        // not al: Modified
        await unitOfWork.SaveChangesAsync(cancellationToken);  // yaz (interceptor UpdatedAt'i doldurur)

        return BaseResult<object>.Success();
    }
}