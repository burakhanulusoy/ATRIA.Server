using ATRIA.Application.Extensions;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.IntegrationTests.Setup;

// Bir testin kendi şirketi. Kişiler doğrudan veritabanına yazılır: her testte İK ekranlarından geçmek gerekmez.
public sealed class TestCompany(AtriaApi api, Company company)
{
    private static int lastPhoneNumber;   // Doğrulama kodu telefona göre bulunur: bütün testlerde herkesin numarası ayrı

    public Guid Id { get { return company.Id; } }
    public string Code { get { return company.Code; } }

    public async Task<TestPerson> AddPersonAsync(
        string role = RoleNames.Employee, string loginName = "ahmet.yilmaz", AccountStatus status = AccountStatus.Active)
    {
        bool isActive = status == AccountStatus.Active;   // Aktif kişi KVKK metnini onaylamıştır, ilk girişini bekleyen onaylamamıştır
        DateTime? acceptedAt = isActive ? DateTime.UtcNow : null;
        string password = $"Aa1{Guid.NewGuid():N}";       // Şifre kurallarına uyar, her çalıştırmada farklı

        var user = new AppUser
        {
            UserName = $"{Code}:{loginName}",
            LoginName = loginName,
            Email = $"{loginName}@{Code.ToLowerInvariant()}.test",
            EmailConfirmed = true,
            PhoneNumber = $"+90555000{Interlocked.Increment(ref lastPhoneNumber):D4}",
            FirstName = "Test",
            LastName = loginName,
            Title = role,
            CompanyId = Id,
            Status = status,
            KvkkAcceptedAt = acceptedAt,
            KvkkAcceptedVersion = isActive ? KvkkNotice.CurrentVersion : null,
            KvkkVersionAcceptedAt = acceptedAt
        };

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        UserManager<AppUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        (await userManager.CreateAsync(user, password)).EnsureSucceeded();
        (await userManager.AddToRoleAsync(user, role)).EnsureSucceeded();

        // Özlük kaydı: Profilim ve izin ekranları buradan okur
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.EmployeeProfiles.Add(new EmployeeProfile { CompanyId = Id, UserId = user.Id, AnnualLeaveDays = 14 });
        await context.SaveChangesAsync();

        return new TestPerson(user.Id, Code, loginName, password, user.PhoneNumber);
    }
}

// Testteki kişi: giriş ekranına yazacakları ve telefonu
public sealed record TestPerson(Guid Id, string CompanyCode, string LoginName, string Password, string PhoneNumber);