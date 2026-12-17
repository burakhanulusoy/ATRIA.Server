using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Application.Features.AuditLogs.Results;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Handlers;

// İşlem kaydı tablosu: süzgece uyan kayıtlar, yeniden eskiye, 20'li sayfa. Listeye bakmak kayda girmez.
public class GetAuditLogsHandler(
    ICurrentUserService currentUser,
    IAuditLogReadService auditLogReadService) : IRequestHandler<GetAuditLogsQuery, BaseResult<PagedResult<AuditLogListItemResult>>>
{
    private const int PageSize = 20;

    public async Task<BaseResult<PagedResult<AuditLogListItemResult>>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        if (!AuditLogAccess.CanView(currentUser))
        {
            return BaseResult<PagedResult<AuditLogListItemResult>>.Forbidden(AuditLogAccess.ForbiddenMessage);
        }

        AuditLogQueryFilter filter = AuditLogFilterBuilder.Build(request, AppTimeZone.TodayInTurkey());
        int page = request.Page ?? 1;

        var (rows, totalCount) = await auditLogReadService.GetPageAsync(filter, page, PageSize, cancellationToken);

        return BaseResult<PagedResult<AuditLogListItemResult>>.Success(new PagedResult<AuditLogListItemResult>
        {
            Items = rows.Select(AuditLogItemMapper.ToListItem).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = PageSize
        });
    }
}