using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.MyProfile.Commands;
using ATRIA.Application.Features.MyProfile.Results;
using ATRIA.Application.Features.Notifications.Results;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Jobs;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace ATRIA.IntegrationTests.Auth;

// Hesabı ele geçirmeye karşı korumalar
public class AccountProtectionTests(AtriaFixture atria)
{
    [Fact]
    public async Task SecuredAccount_IsClosed_AndManagementIsTold()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        Visitor openTab = await atria.LogInAsync(person);
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));

        // Kişi güvenlik e-postasındaki "Bu işlemi ben yapmadım" bağlantısına basıyor
        ApiResponse<SecureAccountResult> secured = await new Visitor(atria.Api).PostAsync<SecureAccountResult>(
            "/api/auth/secure-account/confirm", new ConfirmSecureAccountCommand { Token = await CreateReportLinkAsync(person) });
        Assert.Equal(HttpStatusCode.OK, secured.Status);

        // Açık oturum düştü, doğru şifre de geçmiyor: şifreyi bilen hırsız dışarıda kaldı
        Assert.Equal(HttpStatusCode.Unauthorized, await openTab.OpenAsync("/api/profile"));
        Assert.Equal(HttpStatusCode.Forbidden, (await new Visitor(atria.Api).SendPasswordAsync(person)).Status);

        foreach (Visitor visitor in new[] { humanResources, manager })
        {
            NotificationResult notification = Assert.Single(
                await visitor.OpenBellAsync(), n => n.Kind == NotificationKind.AccountSecured);
            Assert.Equal(person.Id, notification.TargetId);
        }
    }

    [Fact]
    public async Task ManagersNewPhone_StartsWorkingOnlyAfter24Hours()
    {
        // İK'nın hesabını ele geçiren biri müdürün kodlarını hemen kendi telefonuna yönlendiremesin
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson manager = await company.AddPersonAsync(RoleNames.Manager, "selim.erturk");
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));
        string newPhone = manager.PhoneNumber.Replace("+90555000", "+90555111");
        string infoPath = $"/api/people/{manager.Id}/personal-info";

        PersonalInfoResult info = (await humanResources.GetAsync<PersonalInfoResult>(infoPath)).Data;
        ApiResponse<bool> changed = await humanResources.PutAsync<bool>("/api/people/personal-info", new UpdatePersonalInfoCommand(
            manager.Id, info.FirstName, info.LastName, info.Email, newPhone, null, null, null, null, null, null));
        Assert.Equal(HttpStatusCode.OK, changed.Status);

        // Süre dolmadan iş çalışsa bile numara değişmez
        await ApplyPendingPhoneAsync(manager);
        PersonalInfoResult waiting = (await humanResources.GetAsync<PersonalInfoResult>(infoPath)).Data;
        Assert.Equal(manager.PhoneNumber, waiting.PhoneNumber);
        Assert.Equal(newPhone, waiting.PendingPhoneNumber);

        // 24 saat geçti: giriş kodu artık yeni telefona gidiyor
        await EndWaitingAsync(manager);
        await ApplyPendingPhoneAsync(manager);
        Visitor managersTab = await atria.LogInAsync(manager with { PhoneNumber = newPhone });

        IReadOnlyList<NotificationResult> bell = await managersTab.OpenBellAsync();
        Assert.Single(bell, n => n.Kind == NotificationKind.PhoneChangeScheduled);
        Assert.Single(bell, n => n.Kind == NotificationKind.PhoneChanged);
    }

    [Fact]
    public async Task BackupCode_WorksOnlyOnce()
    {
        // Yedek kod sadece uygulama sahibinde var: telefonunu kaybederse numarasını düzeltecek kimse yok
        TestPerson owner = await atria.AddOwnerAsync();
        Visitor openTab = await atria.LogInAsync(owner);
        NewBackupCodesResult created = (await openTab.PostAsync<NewBackupCodesResult>("/api/profile/backup-codes")).Data;
        await openTab.PostAsync<bool>("/api/profile/backup-codes/confirm", new ConfirmBackupCodesCommand(created.BatchId));

        ApiResponse<LoginResult> first = await LogInWithBackupCodeAsync(owner, created.Codes[0]);
        ApiResponse<LoginResult> second = await LogInWithBackupCodeAsync(owner, created.Codes[0]);

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(HttpStatusCode.BadRequest, second.Status);
    }

    [Fact]
    public async Task TrustedDevice_SkipsTheCode_OnlyForItsOwner()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        TestPerson colleague = await company.AddPersonAsync(loginName: "ayse.kaya");
        var browser = new Visitor(atria.Api);

        ApiResponse<LoginResult> firstStep = await browser.SendPasswordAsync(person);
        ApiResponse<LoginResult> secondStep = await browser.PostAsync<LoginResult>("/api/auth/login/verify", new VerifyLoginCodeCommand(
            firstStep.Data.TwoFactor!.LoginTicket, browser.ReadPhone(person), TrustDevice: true));
        browser.RememberDevice(secondStep.Data.TrustedDeviceToken!);

        // Kod sorulmuyor ama şifre yine şart
        Assert.NotEmpty((await browser.SendPasswordAsync(person)).Data.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.SendPasswordAsync(person, "Yanlis1234")).Status);

        // Aynı bilgisayardan giren iş arkadaşına kod soruluyor
        Assert.NotNull((await browser.SendPasswordAsync(colleague)).Data.TwoFactor);
    }

    // ---------- YARDIMCILAR ----------

    // Güvenlik e-postasındaki bağlantının bileti (testte e-posta gönderilmiyor)
    private async Task<string> CreateReportLinkAsync(TestPerson person)
    {
        string token = string.Empty;

        await atria.Api.UseAsync<IServiceProvider>(async services =>
        {
            AppUser user = (await services.GetRequiredService<UserManager<AppUser>>().FindByIdAsync(person.Id.ToString()))!;
            token = services.GetRequiredService<SuspiciousActivityLinks>().Issue(user, "Şifreniz değiştirildi", DateTime.UtcNow).Value;
            await services.GetRequiredService<AppDbContext>().SaveChangesAsync();
        });

        return token;
    }

    private Task ApplyPendingPhoneAsync(TestPerson person)
    {
        return atria.Api.UseAsync<PendingPhoneChangeJob>(job => job.RunAsync(person.Id, CancellationToken.None));
    }

    // Test 24 saat beklemez: sürenin bitişini geçmişe alır
    private Task EndWaitingAsync(TestPerson person)
    {
        DateTime? justNow = DateTime.UtcNow.AddMinutes(-1);

        return atria.Api.UseAsync<AppDbContext>(context => context.Users
            .Where(user => user.Id == person.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.PendingPhoneEffectiveAt, justNow)));
    }

    private async Task<ApiResponse<LoginResult>> LogInWithBackupCodeAsync(TestPerson owner, string code)
    {
        var visitor = new Visitor(atria.Api);
        ApiResponse<LoginResult> firstStep = await visitor.SendPasswordAsync(owner);

        return await visitor.PostAsync<LoginResult>(
            "/api/auth/login/backup-code", new LoginWithBackupCodeCommand(firstStep.Data.TwoFactor!.LoginTicket, code));
    }
}