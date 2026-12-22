using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Constants;

namespace ATRIA.Application.Features.Support.Helpers;

// Şirket tarafında kim hangi talepleri görür? Müdür hepsini, İK sadece kendi açtıklarını.
// Uçların kuralı (ManagerOrHumanResources) diğer rolleri zaten içeri almaz.
public static class SupportAccess
{
    public static SupportScope ScopeFor(ICurrentUserService currentUser)
    {
        return currentUser.IsInRole(RoleNames.Manager)
            ? SupportScope.ForManager
            : SupportScope.ForOpener(currentUser.UserId ?? Guid.Empty);
    }
}