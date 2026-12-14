using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.WorkTasks.Queries;
using ATRIA.Application.Features.WorkTasks.Results;
using ATRIA.Application.Features.WorkTasks.Services;
using ATRIA.Domain.Constants;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Handlers;

// Ekibin görevleri (14 Aralık 2026 kararı):
//   Müdür: bütün departmanlar (DepartmentId ile tek departmana süzebilir)
//   Departman yöneticisi: sadece yöneticisi olduğu departman (o an: departmandan çıktıysa artık göremez)
//   Diğerleri (İK dahil): 403. İK görevleri toplantı tablosunda ve Excel'de görür (7. adım).
// Sadece toplantı görevleri: kişisel görevler kişinin kendisine özel.
public class GetTeamTasksHandler(
    IWorkTaskReadService taskReadService,
    TaskApproverResolver approverResolver,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetTeamTasksQuery, BaseResult<PagedResult<TeamTaskResult>>>
{
    private const int PageSize = 10;   // Görevlerim ile aynı

    public async Task<BaseResult<PagedResult<TeamTaskResult>>> Handle(GetTeamTasksQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        IReadOnlyCollection<Guid>? departmentIds;
        if (currentUser.IsInRole(RoleNames.Manager))
        {
            departmentIds = null;   // Hepsi
            if (request.DepartmentId is Guid departmentId)
            {
                departmentIds = [departmentId];
            }
        }
        else
        {
            TaskApproverDirectory directory = await approverResolver.LoadAsync(companyId, [], cancellationToken);
            Guid? managedDepartmentId = directory.GetManagedDepartmentId(userId);

            if (managedDepartmentId is null)
            {
                return BaseResult<PagedResult<TeamTaskResult>>.Forbidden("Ekibin görevlerini departman yöneticileri ve müdür görebilir.");
            }

            if (request.DepartmentId is Guid requested && requested != managedDepartmentId)
            {
                return BaseResult<PagedResult<TeamTaskResult>>.Forbidden("Sadece yöneticisi olduğunuz departmanın görevlerini görebilirsiniz.");
            }

            departmentIds = [managedDepartmentId.Value];
        }

        int page = request.Page ?? 1;
        var (rows, totalCount) = await taskReadService.GetTeamTasksPageAsync(
            departmentIds, request.Filter, AppTimeZone.TodayInTurkey(), page, PageSize, cancellationToken);

        return BaseResult<PagedResult<TeamTaskResult>>.Success(new PagedResult<TeamTaskResult>
        {
            Items = mapper.Map<List<TeamTaskResult>>(rows),
            TotalCount = totalCount,
            Page = page,
            PageSize = PageSize
        });
    }
}