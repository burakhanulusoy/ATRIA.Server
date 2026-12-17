using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// İşlem kaydını sadece müdür görür (İK, departman yöneticisi ve çalışan 403; bu deneme de security.forbidden olarak kayda düşer).
// Liste, ayrıntı, özet ve Excel aynı kontrolü kullanır.
public static class AuditLogAccess
{
    public const string ForbiddenMessage = "İşlem kaydını sadece müdür görebilir.";

    public static bool CanView(ICurrentUserService currentUser)
    {
        return currentUser.CompanyId is not null && currentUser.IsInRole(RoleNames.Manager);
    }
}