using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class UpdateWorkInfoHandler(
    UserManager<AppUser> userManager,
    IRepository<Department> departmentRepository,
    IRepository<EmployeeProfile> profileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<UpdateWorkInfoCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateWorkInfoCommand request, CancellationToken cancellationToken)
    {
        // 1) Kişi bu şirketin mi? (elle kontrol)
        AppUser? user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<bool>.NotFound("Kişi bulunamadı.");
        }

        // 2) Sadece taslak. Aktif kişide departman/rol değişikliğinin yan etkileri var (yönetici devri);
        // o işlem Kişiler listesindeki satır işlemleriyle yapılacak.
        if (user.Status != AccountStatus.Draft)
        {
            return BaseResult<bool>.Conflict("Hesabı açılmış kişinin departman ve rolü Kişiler listesinden değiştirilir.");
        }

        // 3) İK rolünü sadece müdür verebilir (validator rolün geçerli olduğunu zaten kontrol etti)
        if (request.Role == RoleNames.HumanResources && !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<bool>.Forbidden("İnsan Kaynakları rolünü sadece müdür verebilir.");
        }

        // 4) Departman bu şirketin mi? Şirket filtresi otomatik: başka şirketinkiyse null döner.
        // Users da yüklenir: kapasiteyi saymak için.
        Department? department = await departmentRepository.GetByIdAsync(request.DepartmentId, d => d.Users);
        if (department is null)
        {
            return BaseResult<bool>.NotFound("Departman bulunamadı.");
        }

        // 5) Kapasite: koltuk tutanlar = aktifler + ilk girişi beklenenler. Taslaklar ve kapalı hesaplar sayılmaz.
        // Kişi zaten bu departmandaysa kendisi sayılmaz (taslak olduğu için zaten sayılmıyor ama kural açık olsun).
        int occupiedSeats = department.Users.Count(u =>
            u.Id != user.Id &&
            (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin));

        if (occupiedSeats >= department.Capacity)
        {
            return BaseResult<bool>.Conflict($"{department.Name} departmanı dolu ({department.Capacity} kişi). Kapasiteyi Departmanlar sayfasından artırabilirsiniz.");
        }

        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);
        if (profile is null)
        {
            return BaseResult<bool>.NotFound("Kişinin özlük bilgileri bulunamadı.");
        }

        // 6) Yeni değerleri yaz: departman ve ünvan -> AppUser; tarih, sözleşme, izin -> EmployeeProfile.
        // Rol, AppUser'ın bir alanı değil (UserRoles tablosu); eşleme onu atlar, aşağıda ayrıca işlenir.
        mapper.Map(request, user);
        mapper.Map(request, profile);

        // 7) Rol ve bilgiler TEK transaction'da.
        // Neden transaction? Rol işlemleri (RemoveFromRoles, AddToRole) ve UpdateAsync her biri AYRI kayıt yapar.
        // Biri başarısız olursa öncekiler de geri alınsın; kişi rolsüz ya da yarım kalmasın.
        IList<string> currentRoles = await userManager.GetRolesAsync(user);
        bool roleChanged = !(currentRoles.Count == 1 && currentRoles[0] == request.Role);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (roleChanged)
            {
                // Bir kişinin tek rolü olur: eskileri kaldır, yenisini ekle
                if (currentRoles.Count > 0)
                {
                    (await userManager.RemoveFromRolesAsync(user, currentRoles)).EnsureSucceeded();
                }

                (await userManager.AddToRoleAsync(user, request.Role)).EnsureSucceeded();
            }

            // Kullanıcıyı kaydeder; aynı DbContext'te takip edilen profil de aynı SaveChanges ile kaydedilir
            (await userManager.UpdateAsync(user)).EnsureSucceeded();
        }, cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}