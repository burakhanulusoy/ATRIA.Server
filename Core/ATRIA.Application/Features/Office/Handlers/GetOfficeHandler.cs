using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Office.Helpers;
using ATRIA.Application.Features.Office.Queries;
using ATRIA.Application.Features.Office.Results;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Office.Handlers;

public class GetOfficeHandler(
    IRepository<Department> departmentRepository,
    IPresenceStore presenceStore,
    PresenceService presenceService,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetOfficeQuery, BaseResult<OfficeResult>>
{
    public async Task<BaseResult<OfficeResult>> Handle(GetOfficeQuery request, CancellationToken cancellationToken)
    {
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<OfficeResult>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Bütün katlar: sadece açık hesaplar (taslak ve kapalılar ofiste yok) + masa grupları.
        // Şirket ve soft delete filtreleri otomatik (silinmiş gruplar gelmez).
        var departments = await departmentRepository.GetAllAsync(
            d => d.Users.Where(u => u.Status == AccountStatus.Active || u.Status == AccountStatus.PendingFirstLogin),
            d => d.DeskGroups);

        // Şu an kim bağlı (canlı bilgi, bellekte)
        // Şu an kim bağlı ve kim uzakta (canlı bilgi, bellekte): kişi Id -> uzakta mı
        IReadOnlyDictionary<Guid, bool> onlineUsers = await presenceStore.GetOnlineUsersAsync(companyId.Value);

        // Bugün izinli olanlar (veritabanı, tek sorgu)
        IReadOnlySet<Guid> onLeave = await presenceService.GetUsersOnLeaveTodayAsync(companyId.Value, null, cancellationToken);


        // Şu an bir toplantı odasında olanlar (veritabanı, tek sorgu)
        IReadOnlySet<Guid> inMeeting = await presenceService.GetUsersInMeetingAsync(companyId.Value, null, cancellationToken);

        IReadOnlySet<Guid> inCall = await presenceService.GetUsersInCallAsync(companyId.Value, null, cancellationToken);

        bool isCompanyAdmin = currentUser.IsInRole(RoleNames.Manager) || currentUser.IsInRole(RoleNames.HumanResources);
        Guid? currentUserDepartmentId = null;
        var floors = new List<FloorResult>();

        foreach (Department department in departments.OrderByDescending(d => d.Floor))
        {
            // Kişiler: masa kartı bilgileri + hesaplanmış durum
            var people = new Dictionary<Guid, OfficePersonResult>();
            foreach (AppUser user in department.Users)
            {
                OfficePersonResult person = mapper.Map<OfficePersonResult>(user);
                // TryGetValue: sözlükte varsa bağlı (isAway değerini de verir), yoksa bağlı değil
                bool isOnline = onlineUsers.TryGetValue(user.Id, out bool isAway);
                person.Status = PresenceRules.GetEffectiveStatus(onLeave.Contains(user.Id), isOnline, inMeeting.Contains(user.Id), inCall.Contains(user.Id), isAway, user.ChosenStatus);

                person.IsManager = department.ManagerId == user.Id;
                people[user.Id] = person;

                if (user.Id == currentUser.UserId)
                {
                    currentUserDepartmentId = department.Id;
                }
            }

            // Masa grupları: her masaya oturan kişiyi yerleştir
            var seatedIds = new HashSet<Guid>();
            var groups = new List<DeskGroupResult>();
            foreach (DeskGroup group in department.DeskGroups.OrderBy(g => g.SortOrder))
            {
                var desks = new OfficePersonResult?[group.DeskCount];   // Hepsi başta null (boş masa)

                foreach (AppUser user in department.Users.Where(u => u.DeskGroupId == group.Id && u.DeskIndex is not null))
                {
                    int index = user.DeskIndex!.Value;
                    if (index < group.DeskCount)   // Masa sayısı azaltıldıysa dışarıda kalan "Diğer"e düşer
                    {
                        desks[index] = people[user.Id];
                        seatedIds.Add(user.Id);
                    }
                }

                groups.Add(new DeskGroupResult { Id = group.Id, Name = group.Name, Desks = desks });
            }

            // Masası olmayanlar: "Diğer"
            List<OfficePersonResult> unseated = people.Values
                .Where(p => !seatedIds.Contains(p.Id))
                .OrderBy(p => p.FullName)
                .ToList();

            floors.Add(new FloorResult
            {
                DepartmentId = department.Id,
                Name = department.Name,
                Floor = department.Floor,
                Capacity = department.Capacity,
                PeopleCount = people.Count,
                // Müdür, İK ya da BU katın departman yöneticisi
                CanEditLayout = isCompanyAdmin || department.ManagerId == currentUser.UserId,
                Groups = groups,
                Unseated = unseated
            });
        }

        return BaseResult<OfficeResult>.Success(new OfficeResult
        {
            CurrentUserDepartmentId = currentUserDepartmentId,
            Floors = floors
        });
    }
}