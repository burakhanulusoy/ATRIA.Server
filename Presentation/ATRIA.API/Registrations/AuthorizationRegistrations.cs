using ATRIA.API.Authorization;
using ATRIA.Application.Constants;
using ATRIA.Domain.Constants;
using Microsoft.AspNetCore.Authorization;

namespace ATRIA.API.Registrations;

// Yetki kurallarını DI'a kaydeder.
public static class AuthorizationRegistrations
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        // Varsayılan kural: giriş yapmış VE ilk girişini tamamlamış olmak.
        var fallbackPolicy = new AuthorizationPolicyBuilder();
        RequireCompletedSetup(fallbackPolicy);

        services.AddAuthorizationBuilder()
            // VARSAYILAN KURAL (fallback): kuralı yazılmamış her endpoint bunu kullanır.
            // Token'sız → 401. İlk girişi bitmemiş token ile → 403.
            .SetFallbackPolicy(fallbackPolicy.Build())

            // YENİ: İlk giriş endpoint'leri. Sadece giriş yapmış olmak yeter; sınırlı token da kabul edilir.
            .AddPolicy(Policies.FirstLoginSetup, policy =>
            {
                policy.RequireAuthenticatedUser();
            })

            // Şirket kullanıcısı: ilk girişini tamamlamış VE token'ında şirket Id'si var.
            .AddPolicy(Policies.CompanyUser, policy =>
            {
                RequireCompletedSetup(policy);
                policy.RequireClaim(ClaimNames.CompanyId);
            })

            // Müdür ya da İK: ilk girişini tamamlamış, şirket Id'si var VE rolü Manager ya da HumanResources.
            .AddPolicy(Policies.ManagerOrHumanResources, policy =>
            {
                RequireCompletedSetup(policy);
                policy.RequireClaim(ClaimNames.CompanyId);
                policy.RequireRole(RoleNames.Manager, RoleNames.HumanResources);
            })

            // Uygulama sahibi: ilk girişini tamamlamış VE rolü AppOwner.
            .AddPolicy(Policies.AppOwner, policy =>
            {
                RequireCompletedSetup(policy);
                policy.RequireRole(RoleNames.AppOwner);
            });

        return services;
    }

    // YENİ: "Giriş yapmış VE ilk giriş adımlarını bitirmiş" kuralı. Birden çok yerde kullanıldığı için tek yerde.
    // RequireAssertion: kendi koşulumuzu yazmamızı sağlar. Burada: token'da "setupRequired = true" OLMAYACAK.
    private static void RequireCompletedSetup(AuthorizationPolicyBuilder policy)
    {
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context => !context.User.HasClaim(ClaimNames.SetupRequired, "true"));
    }
}