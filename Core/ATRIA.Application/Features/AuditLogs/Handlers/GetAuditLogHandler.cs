using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.AuditLogs.Handlers;

// Bir kaydın ayrıntısı (sağ panel). Başka şirketin kaydı şirket filtresine takılır: 404. Ayrıntıya bakmak kayda girmez.
public class GetAuditLogHandler(
    ICurrentUserService currentUser,
    IAuditLogReadService auditLogReadService) : IRequestHandler<GetAuditLogQuery, BaseResult<AuditLogDetailResult>>
{
    public async Task<BaseResult<AuditLogDetailResult>> Handle(GetAuditLogQuery request, CancellationToken cancellationToken)
    {
        if (!AuditLogAccess.CanView(currentUser))
        {
            return BaseResult<AuditLogDetailResult>.Forbidden(AuditLogAccess.ForbiddenMessage);
        }

        AuditLog? log = await auditLogReadService.GetByIdAsync(request.Id, cancellationToken);
        if (log is null)
        {
            return BaseResult<AuditLogDetailResult>.NotFound("Kayıt bulunamadı.");
        }

        return BaseResult<AuditLogDetailResult>.Success(AuditLogItemMapper.ToDetail(log));
    }
}