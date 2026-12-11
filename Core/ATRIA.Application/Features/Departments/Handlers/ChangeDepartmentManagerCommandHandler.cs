using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Departments.Commands;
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

        // ---------- 3) DEĞİŞİKLİK (tek transaction) ----------
        // Bütün kontroller yukarıda bitti; buraya sadece "yapılacak işler" giriyor.
        // Rol işlemleri ve departman kaydı ya birlikte olur ya hiçbiri olmaz.
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await PromoteToDepartmentManagerAsync(newManager);

            if (oldManager != null)
            {
                await DemoteToEmployeeAsync(oldManager);
            }

            department.ManagerId = newManager.Id;
            departmentRepository.Update(department);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return BaseResult<object>.Success();
    }

    // Çalışansa "Departman yöneticisi" yap. Müdür ya da İK'ysa rolüne dokunma (zaten daha geniş yetkisi var).
    private async Task PromoteToDepartmentManagerAsync(AppUser user)
    {
        if (await userManager.IsInRoleAsync(user, RoleNames.Employee))
        {
            EnsureSucceeded(await userManager.RemoveFromRoleAsync(user, RoleNames.Employee));
            EnsureSucceeded(await userManager.AddToRoleAsync(user, RoleNames.DepartmentManager));
        }
    }

    // Departman yöneticisiyse "Çalışan" yap. (Bir kişi sadece kendi departmanını yönetebildiği için,
    // yöneticiliği alınınca artık yönettiği bir departman kalmıyor.)
    private async Task DemoteToEmployeeAsync(AppUser user)
    {
        if (await userManager.IsInRoleAsync(user, RoleNames.DepartmentManager))
        {
            EnsureSucceeded(await userManager.RemoveFromRoleAsync(user, RoleNames.DepartmentManager));
            EnsureSucceeded(await userManager.AddToRoleAsync(user, RoleNames.Employee));
        }
    }

    // Identity işlemleri hata FIRLATMAZ, sonucu IdentityResult olarak döner.
    // Transaction'ın geri alınabilmesi için başarısız sonucu exception'a çeviriyoruz:
    // exception fırlarsa ExecuteInTransactionAsync commit'e hiç ulaşmaz ve her şey geri alınır.
    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            string errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Rol değiştirilemedi: {errors}");
        }
    }
}