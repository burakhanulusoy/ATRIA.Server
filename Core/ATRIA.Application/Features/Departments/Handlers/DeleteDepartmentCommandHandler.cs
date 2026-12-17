using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

public class DeleteDepartmentCommandHandler(
    IRepository<Department> departmentRepository,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    IRepository<Conversation> conversationRepository) : IRequestHandler<DeleteDepartmentCommand, BaseResult<object>>
{
    public async Task<BaseResult<object>> Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
    {
        // Şirket filtresi otomatik. Users: departmandaki BÜTÜN kullanıcılar (taslak ve kapalı dahil), takip edilir.
        Department? department = await departmentRepository.GetByIdAsync(request.Id, d => d.Users);
        if (department is null)
        {
            return BaseResult<object>.NotFound("Departman bulunamadı.");
        }

        // Silmeyi sadece AÇIK hesaplar engeller (listede görünen kişiler).
        // Tasarımdaki uyarının metni: "Bu departmanda hâlâ 4 kişi var. Önce bu kişileri başka bir departmana taşıyın..."
        int activeCount = department.Users.Count(u =>
            u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin);

        if (activeCount > 0)
        {
            return BaseResult<object>.Conflict(
                $"Bu departmanda hâlâ {activeCount} kişi var. Önce bu kişileri başka bir departmana taşıyın, sonra departmanı silebilirsiniz.");
        }

        // Taslakların departman seçimi boşaltılır: İK hesabı açarken yeni bir departman seçer
        // (hesap açmadaki eksik kontrolü "Departman seçilmedi." der).
        // Kapalı hesaplara dokunulmaz: hangi departmanda çalıştıkları geçmiş kaydı olarak kalır.
        foreach (AppUser draft in department.Users.Where(u => u.Status == AccountStatus.Draft))
        {
            draft.DepartmentId = null;
        }

        department.ManagerId = null;

        // Soft delete (AuditInterceptor). Taslak değişiklikleri de aynı SaveChanges'te kaydedilir.
        departmentRepository.Delete(department);

        // Kanal arşive alınır (soft delete): mesajlar silinmez, sadece kanal listelerden kalkar
        Conversation? channel = await conversationRepository.GetFirstAsync(c =>
            c.DepartmentId == department.Id && c.Type == ConversationType.DepartmentChannel);
        if (channel is not null)
        {
            conversationRepository.Delete(channel);
        }

        // İşlem kaydı: silmeyle aynı SaveChanges'te yazılır. Departmanı boşalan taslaklar ayrıntıda.
        int draftCount = department.Users.Count(u => u.Status == AccountStatus.Draft);
        var details = new List<AuditLogDetail>();
        if (draftCount > 0)
        {
            details.Add(new AuditLogDetail { Label = "Departmanı boşalan taslak", Value = draftCount.ToString() });
        }

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.DepartmentDeleted,
            TargetType = AuditTargetType.Department,
            TargetId = department.Id,
            TargetName = department.Name,
            Details = details
        }, cancellationToken);


        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<object>.Success();
    }
}