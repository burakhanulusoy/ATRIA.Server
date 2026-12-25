using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Departments.Handlers;

public class ChangeDepartmentManagerCommandHandler(
    IRepository<Department> departmentRepository,
    UserManager<AppUser> userManager,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    PersonNotifier personNotifier,
    ICurrentUserService currentUser)
    : IRequestHandler<ChangeDepartmentManagerCommand, BaseResult<object>>
{
    public async Task<BaseResult<object>> Handle(ChangeDepartmentManagerCommand request, CancellationToken cancellationToken)
    {
        // ---------- 1) DEPARTMAN ----------
        // Şirket filtresi OTOMATİK (Department, CompanyEntity'den türüyor): başka şirketin departmanı bulunamaz.
        // Mevcut yöneticiyi de yüklüyoruz, çünkü rolünü değiştireceğiz.
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, d => d.Manager);
        if (department == null)
        {
            return BaseResult<object>.NotFound("Departman bulunamadı.");
        }

        // Zaten yöneticiyse yapılacak bir şey yok.
        if (department.ManagerId == request.ManagerId)
        {
            return BaseResult<object>.Success();
        }

        // ---------- 2) YENİ YÖNETİCİ ----------
        AppUser? newManager = await userManager.FindByIdAsync(request.ManagerId.ToString());

        // !!! DİKKAT: AppUser'da ŞİRKET FİLTRESİ YOK (DbContext adımında konuşmuştuk: girişte şirket henüz bilinmiyor).
        // FindByIdAsync başka bir şirketin kullanıcısını da bulabilir. Bu yüzden şirketi ELLE kontrol ediyoruz.
        // Başka şirketin kullanıcısıysa "bulunamadı" diyoruz; o kişinin var olduğunu bile söylemiyoruz.
        if (newManager == null || newManager.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<object>.NotFound("Kişi bulunamadı.");
        }

        // Yönetici, bu departmandaki kişilerden biri olmalı.
        // (Bu kontrol aslında şirketi de garanti ediyor, çünkü departman zaten bizim şirketimizin. Yukarıdaki şirket
        //  kontrolünü yine de ayrıca yazıyoruz: kural açıkça görünsün ve ileride bu kod değişirse güvenlik kendiliğinden kalsın.)
        if (newManager.DepartmentId != department.Id)
        {
            return BaseResult<object>.Fail("ManagerId", "Departman yöneticisi bu departmandaki kişilerden biri olmalı.");
        }

        if (newManager.Status != AccountStatus.Active && newManager.Status != AccountStatus.PendingFirstLogin)
        {
            return BaseResult<object>.Fail("ManagerId", "Hesabı aktif olmayan biri yönetici yapılamaz.");
        }

        AppUser? oldManager = department.Manager;


        // İşlem kaydı: rol değişimleri ÖNCEDEN hesaplanır (aşağıdaki Promote/Demote ile aynı kural)
        bool newManagerPromoted = await userManager.IsInRoleAsync(newManager, RoleNames.Employee);
        bool oldManagerDemoted = oldManager != null && await userManager.IsInRoleAsync(oldManager, RoleNames.DepartmentManager);
        AuditEntry auditEntry = BuildAuditEntry(department, oldManager, newManager, newManagerPromoted, oldManagerDemoted);

        // ---------- 3) DEĞİŞİKLİK (tek transaction) ----------
        // Bütün kontroller yukarıda bitti; buraya sadece "yapılacak işler" giriyor.
        // Rol işlemleri ve departman kaydı ya birlikte olur ya hiçbiri olmaz.
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await PromoteToDepartmentManagerAsync(newManager);
            // Kayıt rollerle ve departmanla aynı işlemde yazılır
            await auditLog.AddAsync(auditEntry, cancellationToken);

            if (oldManager != null)
            {
                await DemoteToEmployeeAsync(oldManager);
            }

            department.ManagerId = newManager.Id;
            departmentRepository.Update(department);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        await personNotifier.ManagerChangedAsync(newManager, department);

        return BaseResult<object>.Success();
    }


    // "Yönetici: Zeynep Arslan → Ahmet Yılmaz"; iki kişinin rol değişimi ayrıntıda
    private static AuditEntry BuildAuditEntry(Department department, AppUser? oldManager, AppUser newManager, bool newManagerPromoted, bool oldManagerDemoted)
    {
        var changes = new AuditChangeList();
        changes.Track("Yönetici", oldManager?.FullName, newManager.FullName);

        string managerRole = DisplayNames.ForRole(RoleNames.DepartmentManager);
        string employeeRole = DisplayNames.ForRole(RoleNames.Employee);

        var details = new List<AuditLogDetail>();
        if (newManagerPromoted)
        {
            details.Add(new AuditLogDetail { Label = newManager.FullName, Value = $"{employeeRole} → {managerRole}" });
        }

        if (oldManagerDemoted)
        {
            details.Add(new AuditLogDetail { Label = oldManager!.FullName, Value = $"{managerRole} → {employeeRole}" });
        }

        return new AuditEntry
        {
            Event = AuditEvents.DepartmentManagerChanged,
            TargetType = AuditTargetType.Department,
            TargetId = department.Id,
            TargetName = department.Name,
            Summary = changes.BuildSummary(),
            Changes = changes.Items,
            Details = details
        };
    }

    // Çalışansa "Departman yöneticisi" yap. Müdür ya da İK'ysa rolüne dokunma (zaten daha geniş yetkisi var).
    // EnsureSucceeded: ATRIA.Application/Extensions/IdentityResultExtensions.cs içindeki ortak metot.
    // Identity işlemi başarısızsa exception fırlatır; ExecuteInTransactionAsync commit'e ulaşmaz ve her şey geri alınır.
    private async Task PromoteToDepartmentManagerAsync(AppUser user)
    {
        if (await userManager.IsInRoleAsync(user, RoleNames.Employee))
        {
            (await userManager.RemoveFromRoleAsync(user, RoleNames.Employee)).EnsureSucceeded();
            (await userManager.AddToRoleAsync(user, RoleNames.DepartmentManager)).EnsureSucceeded();
        }
    }

    // Departman yöneticisiyse "Çalışan" yap. (Bir kişi sadece kendi departmanını yönetebildiği için,
    // yöneticiliği alınınca artık yönettiği bir departman kalmıyor.)
    private async Task DemoteToEmployeeAsync(AppUser user)
    {
        if (await userManager.IsInRoleAsync(user, RoleNames.DepartmentManager))
        {
            (await userManager.RemoveFromRoleAsync(user, RoleNames.DepartmentManager)).EnsureSucceeded();
            (await userManager.AddToRoleAsync(user, RoleNames.Employee)).EnsureSucceeded();
        }
    }
}