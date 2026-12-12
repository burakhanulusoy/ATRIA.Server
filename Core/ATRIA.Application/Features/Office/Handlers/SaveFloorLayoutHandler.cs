using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.Office.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Office.Handlers;

public class SaveFloorLayoutHandler(
    IRepository<Department> departmentRepository,
    IRepository<DeskGroup> deskGroupRepository,
    IUnitOfWork unitOfWork,
    IOfficeNotifier officeNotifier,
    ICurrentUserService currentUser) : IRequestHandler<SaveFloorLayoutCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(SaveFloorLayoutCommand request, CancellationToken cancellationToken)
    {
        // ---------- 1) KAT ve YETKİ ----------
        // Şirket filtresi otomatik. Kullanıcılar ve gruplar takip edilir (değiştireceğiz).
        Department? department = await departmentRepository.GetByIdAsync(request.DepartmentId, d => d.Users, d => d.DeskGroups);
        if (department is null)
        {
            return BaseResult<bool>.NotFound("Kat bulunamadı.");
        }

        bool canEdit = currentUser.IsInRole(RoleNames.Manager)
                    || currentUser.IsInRole(RoleNames.HumanResources)
                    || department.ManagerId == currentUser.UserId;
        if (!canEdit)
        {
            return BaseResult<bool>.Forbidden("Bu katın düzenini sadece departman yöneticisi, İK ve müdür değiştirebilir.");
        }

        // ---------- 2) İÇERİK KONTROLÜ ----------
        // Masaya sadece BU katın açık hesapları oturabilir
        var floorPeople = department.Users
            .Where(u => u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin)
            .ToDictionary(u => u.Id);

        bool hasStranger = request.Groups
            .SelectMany(g => g.Desks)
            .Any(id => id.HasValue && !floorPeople.ContainsKey(id.Value));
        if (hasStranger)
        {
            return BaseResult<bool>.Fail("Groups", "Bu katta olmayan bir kişi masaya yerleştirilemez.", ErrorType.Validation);
        }

        // Id'si verilen gruplar bu katın grupları olmalı
        var existingGroups = department.DeskGroups.ToDictionary(g => g.Id);
        bool hasUnknownGroup = request.Groups.Any(g => g.Id.HasValue && !existingGroups.ContainsKey(g.Id.Value));
        if (hasUnknownGroup)
        {
            return BaseResult<bool>.NotFound("Masa grubu bulunamadı.");
        }

        // ---------- 3) KAYDET (iki aşama, tek transaction) ----------
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // AŞAMA 1: Katın bütün masalarını boşalt ve kaydet.
            // Neden ayrı kayıt? Yer değiştirmede (Ahmet <-> Zeynep) "aynı masaya iki kişi" kuralına takılmamak için.
            foreach (AppUser user in department.Users.Where(u => u.DeskGroupId is not null))
            {
                user.DeskGroupId = null;
                user.DeskIndex = null;
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // AŞAMA 2a: Listede olmayan gruplar silinir (soft delete)
            var keptIds = request.Groups.Where(g => g.Id.HasValue).Select(g => g.Id!.Value).ToHashSet();
            foreach (DeskGroup removed in department.DeskGroups.Where(g => !keptIds.Contains(g.Id)).ToList())
            {
                deskGroupRepository.Delete(removed);
            }

            // AŞAMA 2b: Gruplar güncellenir/oluşturulur, kişiler masalarına oturur
            for (int order = 0; order < request.Groups.Count; order++)
            {
                DeskGroupInput input = request.Groups[order];

                DeskGroup group;
                if (input.Id.HasValue)
                {
                    group = existingGroups[input.Id.Value];
                }
                else
                {
                    // Yeni grup: Id, BaseEntity'de oluşturulurken verilir (Guid v7); kişilere hemen yazabiliriz
                    group = new DeskGroup { CompanyId = department.CompanyId, DepartmentId = department.Id };
                    deskGroupRepository.Add(group);
                }

                group.Name = input.Name.Trim();
                group.DeskCount = input.DeskCount;
                group.SortOrder = order;

                for (int deskIndex = 0; deskIndex < input.Desks.Count; deskIndex++)
                {
                    Guid? userId = input.Desks[deskIndex];
                    if (userId.HasValue)
                    {
                        AppUser user = floorPeople[userId.Value];
                        user.DeskGroupId = group.Id;
                        user.DeskIndex = deskIndex;
                    }
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        // ---------- 4) CANLI YAYIN ----------
        // Açık ofis ekranları bu katı yeniden yükler
        await officeNotifier.LayoutChangedAsync(department.CompanyId, department.Id);

        return BaseResult<bool>.Success(true);
    }
}