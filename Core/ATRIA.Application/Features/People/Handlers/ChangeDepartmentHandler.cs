using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Results;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class ChangeDepartmentHandler(
    UserManager<AppUser> userManager,
    IAuditLog auditLog,
    IRepository<Department> departmentRepository,
    IUnitOfWork unitOfWork,
    PersonNotifier personNotifier,
    ICurrentUserService currentUser) : IRequestHandler<ChangeDepartmentCommand, BaseResult<ManagerVacancyResult>>
{
    public async Task<BaseResult<ManagerVacancyResult>> Handle(ChangeDepartmentCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<ManagerVacancyResult>.NotFound("Kişi bulunamadı.");
        }

        // Taslakta departman, iş bilgileri sayfasından seçilir; kapalı hesap taşınmaz
        if (user.Status != AccountStatus.Active && user.Status != AccountStatus.PendingFirstLogin)
        {
            return BaseResult<ManagerVacancyResult>.Conflict("Sadece açık hesapların departmanı değiştirilebilir.");
        }

        // Müdürün departmanı yok (bütün şirketin müdürü)
        if (user.DepartmentId is null)
        {
            return BaseResult<ManagerVacancyResult>.Conflict("Bu kişi bir departmana bağlı değil.");
        }

        // Zaten o departmandaysa yapılacak bir şey yok
        if (user.DepartmentId == request.DepartmentId)
        {
            return BaseResult<ManagerVacancyResult>.Success(new ManagerVacancyResult(false, null));
        }

        // Yeni departman (şirket filtresi otomatik) + kapasite
        Department? newDepartment = await departmentRepository.GetByIdAsync(request.DepartmentId, d => d.Users);
        if (newDepartment is null)
        {
            return BaseResult<ManagerVacancyResult>.NotFound("Departman bulunamadı.");
        }

        int occupiedSeats = newDepartment.Users.Count(u =>
            u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin);
        if (occupiedSeats >= newDepartment.Capacity)
        {
            return BaseResult<ManagerVacancyResult>.Conflict($"{newDepartment.Name} departmanı dolu ({newDepartment.Capacity} kişi).");
        }

        // Eski departman: kişi onun yöneticisi mi?
        Department? oldDepartment = await departmentRepository.GetByIdAsync(user.DepartmentId.Value);
        bool wasManager = oldDepartment is not null && oldDepartment.ManagerId == user.Id;
        bool demoted = wasManager && await userManager.IsInRoleAsync(user, RoleNames.DepartmentManager);


        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // İşlem kaydı: departman, rol ve yöneticilikle aynı işlemde yazılır
            await auditLog.AddAsync(BuildAuditEntry(user, oldDepartment, newDepartment, wasManager, demoted), cancellationToken);
            if (wasManager)
            {
                // Yöneticilik boşalır; kişi yeni departmanda çalışan olarak başlar
                oldDepartment!.ManagerId = null;

                if (await userManager.IsInRoleAsync(user, RoleNames.DepartmentManager))
                {
                    (await userManager.RemoveFromRoleAsync(user, RoleNames.DepartmentManager)).EnsureSucceeded();
                    (await userManager.AddToRoleAsync(user, RoleNames.Employee)).EnsureSucceeded();
                }
            }

            user.DepartmentId = newDepartment.Id;

            // Masası boşalır (yeni katta / kapalı hesapta eski masa geçersiz)
            user.DeskGroupId = null;
            user.DeskIndex = null;

            // Kullanıcıyı kaydeder; takip edilen eski departmandaki ManagerId değişikliği de aynı SaveChanges'te kaydedilir
            (await userManager.UpdateAsync(user)).EnsureSucceeded();
        }, cancellationToken);

        await personNotifier.DepartmentChangedAsync(user, oldDepartment, newDepartment);


        return BaseResult<ManagerVacancyResult>.Success(new ManagerVacancyResult(wasManager, wasManager ? oldDepartment!.Name : null));
    }


    // "Departman: Yazılım → Maliye"; yöneticiyse rolü de değişir ve eski departman yöneticisiz kalır
    private static AuditEntry BuildAuditEntry(AppUser user, Department? oldDepartment, Department newDepartment, bool wasManager, bool demoted)
    {
        var changes = new AuditChangeList();
        changes.Track("Departman", oldDepartment?.Name, newDepartment.Name);
        if (demoted)
        {
            changes.Track("Rol", DisplayNames.ForRole(RoleNames.DepartmentManager), DisplayNames.ForRole(RoleNames.Employee));
        }

        var details = new List<AuditLogDetail>();
        if (wasManager)
        {
            details.Add(new AuditLogDetail { Label = "Yöneticisiz kalan departman", Value = oldDepartment!.Name });
        }

        return new AuditEntry
        {
            Event = AuditEvents.PersonDepartmentChanged,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = newDepartment.Name,
            Summary = changes.BuildSummary(),
            Changes = changes.Items,
            Details = details
        };
    }

}