using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Helpers;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class UpdateWorkInfoHandler(
    UserManager<AppUser> userManager,
    IAuditLog auditLog,
    IRepository<Department> departmentRepository,
    IRepository<EmployeeProfile> profileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper,
    LeaveEntitlementService entitlementService,
    PersonNotifier personNotifier,
    LeaveNotificationService leaveNotifications) : IRequestHandler<UpdateWorkInfoCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateWorkInfoCommand request, CancellationToken cancellationToken)
    {
        // 1) Kişi bu şirketin mi? (elle kontrol)
        AppUser? user = await userManager.FindByIdAsync(request.Id.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<bool>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status == AccountStatus.Closed)
        {
            return BaseResult<bool>.Conflict("Kapatılmış bir hesabın bilgileri değiştirilemez.");
        }

        // 2) İK rolünü sadece müdür verebilir
        if (request.Role == RoleNames.HumanResources && !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<bool>.Forbidden("İnsan Kaynakları rolünü sadece müdür verebilir.");
        }

        IList<string> currentRoles = await userManager.GetRolesAsync(user);
        bool isDraft = user.Status == AccountStatus.Draft;

        // 3) AÇIK HESAP: departman ve rol buradan değişmez (yan etkileri var: yönetici devri, kapasite).
        // Departman -> "Departman değiştir" işlemi. Departman yöneticiliği -> Departmanlar sayfası.
        if (!isDraft)
        {
            if (request.DepartmentId != user.DepartmentId)
            {
                return BaseResult<bool>.Conflict("Departman, Kişiler listesindeki \"Departman değiştir\" işlemiyle değiştirilir.");
            }

            if (!currentRoles.Contains(request.Role))
            {
                return BaseResult<bool>.Conflict("Hesabı açılmış kişinin rolü buradan değiştirilemez.");
            }
        }

        // 4) Departman bu şirketin mi? (şirket filtresi otomatik)
        Department? department = await departmentRepository.GetByIdAsync(request.DepartmentId, d => d.Users);
        if (department is null)
        {
            return BaseResult<bool>.NotFound("Departman bulunamadı.");
        }

        // 5) Kapasite sadece TASLAKTA kontrol edilir (açık hesapta departman zaten değişmiyor)
        if (isDraft)
        {
            int occupiedSeats = department.Users.Count(u =>
                u.Id != user.Id &&
                (u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin));

            if (occupiedSeats >= department.Capacity)
            {
                return BaseResult<bool>.Conflict($"{department.Name} departmanı dolu ({department.Capacity} kişi). Kapasiteyi Departmanlar sayfasından artırabilirsiniz.");
            }
        }

        EmployeeProfile? profile = await profileRepository.GetFirstAsync(p => p.UserId == user.Id);
        if (profile is null)
        {
            return BaseResult<bool>.NotFound("Kişinin özlük bilgileri bulunamadı.");
        }

        // YILLIK İZİN HAKKI DEĞİŞİYOR MU? Hesabı açık kişide değişiklik gerekçeyle kaydedilir.
        // Taslakta hak ilk kez giriliyor sayılır, kayıt gerekmez. Kayıt aşağıdaki kayıtla AYNI işlemde yazılır.
        LeaveEntitlementChange? entitlementChange = null;

        if (!isDraft && request.AnnualLeaveDays != profile.AnnualLeaveDays)
        {
            Guid actorId = currentUser.UserId!.Value;

            BaseResult<bool> check = await entitlementService.ValidateChangeAsync(user, request.AnnualLeaveEffectiveYear, request.AnnualLeaveChangeReason, actorId);
            if (!check.IsSuccessful)
            {
                return check;
            }

            entitlementChange = await entitlementService.AddChangeAsync(
                user, profile.AnnualLeaveDays, request.AnnualLeaveDays, request.AnnualLeaveEffectiveYear, request.AnnualLeaveChangeReason!, actorId);
        }


        // İşlem kaydı için değişiklikten ÖNCEKİ hal (departman adı sadece taslakta değişebilir)
        WorkInfoSnapshot before = WorkInfoSnapshot.Take(user, profile);
        string? previousDepartmentName = await FindPreviousDepartmentNameAsync(user, department);

        // 6) Yeni değerleri yaz: departman ve ünvan -> AppUser; tarih, sözleşme, izin -> EmployeeProfile
        mapper.Map(request, user);
        mapper.Map(request, profile);

        // 7) Rol (sadece taslakta değişebilir; açık hesapta yukarıda aynı olduğu garanti edildi) + kayıt
        bool roleChanged = !(currentRoles.Count == 1 && currentRoles[0] == request.Role);

        var changes = new AuditChangeList();
        changes.Track("Departman", previousDepartmentName, department.Name);
        if (roleChanged)
        {
            string? previousRole = currentRoles.Count > 0 ? AuditValueFormat.Text(DisplayNames.ForRole(currentRoles[0])) : null;
            changes.Track("Rol", previousRole, DisplayNames.ForRole(request.Role));
        }

        before.TrackChangesTo(WorkInfoSnapshot.Take(user, profile), changes);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // İşlem kaydı: kayıt, rol ve kullanıcıyla aynı işlemde yazılır
            if (changes.HasChanges)
            {
                await auditLog.AddAsync(new AuditEntry
                {
                    Event = AuditEvents.WorkInfoChanged,
                    TargetType = AuditTargetType.Person,
                    TargetId = user.Id,
                    TargetName = user.FullName,
                    TargetDetail = isDraft ? "Taslak" : department.Name,
                    Summary = changes.BuildSummary(),
                    Changes = changes.Items,
                    Details = BuildEntitlementDetails(entitlementChange),
                    // İK rolü geniş yetki demek: verilirse Kritik
                    Severity = roleChanged && request.Role == RoleNames.HumanResources ? AuditSeverity.Critical : null
                }, cancellationToken);
            }

            if (roleChanged)
            {
                if (currentRoles.Count > 0)
                {
                    (await userManager.RemoveFromRolesAsync(user, currentRoles)).EnsureSucceeded();
                }

                (await userManager.AddToRoleAsync(user, request.Role)).EnsureSucceeded();
            }

            // Kullanıcıyı kaydeder; aynı DbContext'te takip edilen profil de aynı SaveChanges ile kaydedilir
            (await userManager.UpdateAsync(user)).EnsureSucceeded();
        }, cancellationToken);


        // Hak değiştiyse çalışana e-posta ve canlı sinyal (kayıttan SONRA)
        if (entitlementChange is not null)
        {
            await leaveNotifications.NotifyEntitlementChangedAsync(user, entitlementChange);
        }

        if (!isDraft && user.Title != before.Title)
        {
            await personNotifier.TitleChangedAsync(user);
        }

        return BaseResult<bool>.Success(true);
    }


    // Departman değişiyorsa (sadece taslakta) eskisinin adı; değişmiyorsa yenisinin adı (kayda satır girmez)
    private async Task<string?> FindPreviousDepartmentNameAsync(AppUser user, Department newDepartment)
    {
        if (user.DepartmentId == newDepartment.Id)
        {
            return newDepartment.Name;
        }

        if (user.DepartmentId is null)
        {
            return null;
        }

        Department? previous = await departmentRepository.GetByIdAsync(user.DepartmentId.Value);
        return previous?.Name;
    }

    // Yıllık izin hakkı gerekçeyle değiştiyse kaydın ayrıntısı: gerekçe ve hangi yıldan geçerli olduğu
    private static List<AuditLogDetail> BuildEntitlementDetails(LeaveEntitlementChange? entitlementChange)
    {
        if (entitlementChange is null)
        {
            return [];
        }

        return
        [
            new AuditLogDetail { Label = "Yıllık izin gerekçesi", Value = entitlementChange.Reason },
            new AuditLogDetail { Label = "Geçerli olduğu yıl", Value = entitlementChange.EffectiveYear.ToString() }
        ];
    }
}