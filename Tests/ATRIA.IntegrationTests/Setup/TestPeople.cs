using ATRIA.Application.Extensions;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.IntegrationTests.Setup;

// Test kişileri doğrudan veritabanına yazılır: her testte İK ekranlarından geçmek gerekmez.
public static class TestPeople
{
    private static int lastPhoneNumber;   // Doğrulama kodu telefona göre bulunur: bütün testlerde herkesin numarası ayrı

    // company null ise uygulama sahibi: şirket kodu ve özlük kaydı yok
    public static async Task<TestPerson> CreateAsync(
        AtriaApi api, Company? company, string role, string loginName, AccountStatus status = AccountStatus.Active)
    {
        bool isActive = status == AccountStatus.Active;   // Aktif kişi KVKK metnini onaylamıştır, ilk girişini bekleyen onaylamamıştır
        DateTime? acceptedAt = isActive ? DateTime.UtcNow : null;
        string password = $"Aa1{Guid.NewGuid():N}";       // Şifre kurallarına uyar, her çalıştırmada farklı

        var user = new AppUser
        {
            UserName = company is null ? loginName : $"{company.Code}:{loginName}",
            LoginName = loginName,
            Email = $"{loginName}@{company?.Code.ToLowerInvariant() ?? "atria"}.test",
            EmailConfirmed = true,
            PhoneNumber = $"+90555000{Interlocked.Increment(ref lastPhoneNumber):D4}",
            FirstName = "Test",
            LastName = loginName,
            Title = role,
            CompanyId = company?.Id,
            Status = status,
            KvkkAcceptedAt = acceptedAt,
            KvkkAcceptedVersion = isActive ? KvkkNotice.CurrentVersion : null,
            KvkkVersionAcceptedAt = acceptedAt
        };

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        UserManager<AppUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        (await userManager.CreateAsync(user, password)).EnsureSucceeded();
        (await userManager.AddToRoleAsync(user, role)).EnsureSucceeded();

        if (company is not null)
        {
            // Özlük kaydı: Profilim ve izin ekranları buradan okur
            AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            context.EmployeeProfiles.Add(new EmployeeProfile { CompanyId = company.Id, UserId = user.Id, AnnualLeaveDays = 14 });
            await context.SaveChangesAsync();
        }

        return new TestPerson(user.Id, company?.Code ?? string.Empty, loginName, password, user.PhoneNumber);
    }
}

// Testteki kişi: giriş ekranına yazacakları ve telefonu
public sealed record TestPerson(Guid Id, string CompanyCode, string LoginName, string Password, string PhoneNumber);