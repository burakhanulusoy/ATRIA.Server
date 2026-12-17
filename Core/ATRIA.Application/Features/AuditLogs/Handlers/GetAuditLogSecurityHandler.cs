using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Queries;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using MediatR;
using System.Net;

namespace ATRIA.Application.Features.AuditLogs.Handlers;

// Güvenlik bölümü: yetkisiz işlem, istek sınırı, hesap bilgisi değişiklikleri, başarısız girişlerin saat dağılımı
// ve en çok deneme gelen adresler. Hesaplar AuditLogSecurityCalculator'da.
public class GetAuditLogSecurityHandler(
    ICurrentUserService currentUser,
    IAuditLogReadService auditLogReadService) : IRequestHandler<GetAuditLogSecurityQuery, BaseResult<AuditLogSecurityResult>>
{
    public async Task<BaseResult<AuditLogSecurityResult>> Handle(GetAuditLogSecurityQuery request, CancellationToken cancellationToken)
    {
        if (!AuditLogAccess.CanView(currentUser))
        {
            return BaseResult<AuditLogSecurityResult>.Forbidden(AuditLogAccess.ForbiddenMessage);
        }

        var (from, to) = AuditLogPeriod.Resolve(request.From, request.To, AppTimeZone.TodayInTurkey());
        var (fromUtc, toUtc) = AuditLogPeriod.ToUtcRange(from, to);

        List<AuditLogStatRow> rows = await auditLogReadService.GetStatRowsAsync(fromUtc, toUtc, AuditCategory.Security, cancellationToken);

        // "Sonra başarılı giriş" için ilk 5 adresin dönemdeki son başarılı girişi (en fazla 5 küçük sorgu, IP indeksiyle)
        var lastSuccessByIp = new Dictionary<IPAddress, DateTime>();
        foreach (IPAddress ipAddress in AuditLogSecurityCalculator.FindTopIps(rows))
        {
            DateTime? lastSuccessAt = await auditLogReadService.GetLastTimeByIpAsync(
                AuditEvents.LoginSucceeded.Code, ipAddress, fromUtc, toUtc, cancellationToken);
            if (lastSuccessAt.HasValue)
            {
                lastSuccessByIp[ipAddress] = lastSuccessAt.Value;
            }
        }

        return BaseResult<AuditLogSecurityResult>.Success(AuditLogSecurityCalculator.Build(from, to, rows, lastSuccessByIp));
    }
}