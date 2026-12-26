using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Buffers.Text;
using System.Net;
using System.Text;

namespace ATRIA.IntegrationTests.Auth;

// Açık oturum ne zaman geçerli, ne zaman düşer?
public class SessionTests(AtriaFixture atria)
{
    private const string ProfilePath = "/api/profile";   // Giriş yapmış herkesin açabildiği sayfa

    [Fact]
    public async Task RequestWithoutToken_IsRejected()
    {
        var visitor = new Visitor(atria.Api);

        Assert.Equal(HttpStatusCode.Unauthorized, await visitor.OpenAsync(ProfilePath));
    }

    [Fact]
    public async Task TokenWithChangedRole_IsRejected()
    {
        // Çalışan, token'ındaki rolünü "uygulama sahibi" yapıyor. İçerik değişince imza tutmaz.
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync(RoleNames.Employee);
        var visitor = new Visitor(atria.Api);
        LoginResult session = await visitor.LogInAsync(person);

        visitor.UseToken(ReplaceRole(session.AccessToken, RoleNames.Employee, RoleNames.AppOwner));

        Assert.Equal(HttpStatusCode.Unauthorized, await visitor.OpenAsync(ProfilePath));
    }

    [Fact]
    public async Task PasswordReset_EndsTheOpenSession()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var openTab = new Visitor(atria.Api);
        LoginResult session = await openTab.LogInAsync(person);
        Assert.Equal(HttpStatusCode.OK, await openTab.OpenAsync(ProfilePath));

        // Kişi başka bir cihazdan "Şifremi unuttum" ile şifresini yeniliyor
        const string newPassword = "YeniSifre2026";
        await ResetPasswordAsync(person, newPassword);

        // Token'ın süresi dolmadı ama açık oturum hemen düştü, yenilenemiyor da
        Assert.Equal(HttpStatusCode.Unauthorized, await openTab.OpenAsync(ProfilePath));
        ApiResponse<LoginResult> refresh = await RefreshAsync(openTab, session.RefreshToken!);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.Status);

        // Eski şifre geçmiyor, yenisi geçiyor
        var newDevice = new Visitor(atria.Api);
        Assert.Equal(HttpStatusCode.Unauthorized, (await newDevice.SendPasswordAsync(person)).Status);
        Assert.Equal(HttpStatusCode.OK, (await newDevice.SendPasswordAsync(person, newPassword)).Status);
    }

    [Fact]
    public async Task ReusedRefreshToken_ClosesEverySession()
    {
        // Her yenileme token'ı bir kez kullanılır. İkinci kullanım, token'ın çalındığı anlamına gelir.
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var visitor = new Visitor(atria.Api);
        LoginResult session = await visitor.LogInAsync(person);

        ApiResponse<LoginResult> renewed = await RefreshAsync(visitor, session.RefreshToken!);
        Assert.Equal(HttpStatusCode.OK, renewed.Status);

        ApiResponse<LoginResult> reused = await RefreshAsync(visitor, session.RefreshToken!);
        Assert.Equal(HttpStatusCode.Unauthorized, reused.Status);

        // Hırsız mı, gerçek sahibi mi bilinemez: yeni token da kapanır, ikisi de şifreyle girmek zorunda kalır
        ApiResponse<LoginResult> afterTheft = await RefreshAsync(visitor, renewed.Data.RefreshToken!);
        Assert.Equal(HttpStatusCode.Unauthorized, afterTheft.Status);
    }

    [Fact]
    public async Task FirstLogin_OpensTheAppOnlyAfterConsentAndNewPassword()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync(status: AccountStatus.PendingFirstLogin);
        var visitor = new Visitor(atria.Api);

        LoginResult session = await visitor.LogInAsync(person);
        Assert.True(session.RequiresKvkkConsent);
        Assert.True(session.RequiresPasswordChange);
        Assert.Equal(HttpStatusCode.Forbidden, await visitor.OpenAsync(ProfilePath));

        ApiResponse<LoginResult> consent = await visitor.PostAsync<LoginResult>("/api/auth/kvkk-consent");
        visitor.UseToken(consent.Data.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, await visitor.OpenAsync(ProfilePath));

        const string newPassword = "YeniSifre2026";
        ApiResponse<LoginResult> completed = await visitor.PostAsync<LoginResult>(
            "/api/auth/initial-password",
            new SetInitialPasswordCommand { NewPassword = newPassword, ConfirmPassword = newPassword });
        visitor.UseToken(completed.Data.AccessToken);
        Assert.Equal(HttpStatusCode.OK, await visitor.OpenAsync(ProfilePath));
    }

    // ---------- YARDIMCILAR ----------

    private static Task<ApiResponse<LoginResult>> RefreshAsync(Visitor visitor, string refreshToken)
    {
        return visitor.PostAsync<LoginResult>("/api/auth/refresh", new RefreshTokenCommand { RefreshToken = refreshToken });
    }

    // "Şifremi unuttum"un üç ekranı
    private async Task ResetPasswordAsync(TestPerson person, string newPassword)
    {
        var visitor = new Visitor(atria.Api);

        await visitor.PostAsync<PasswordResetRequestResult>("/api/auth/password-reset/request", new RequestPasswordResetCommand
        {
            CompanyCode = person.CompanyCode,
            LoginName = person.LoginName
        });

        ApiResponse<PasswordResetTicketResult> ticket = await visitor.PostAsync<PasswordResetTicketResult>(
            "/api/auth/password-reset/verify",
            new VerifyPasswordResetCommand
            {
                CompanyCode = person.CompanyCode,
                LoginName = person.LoginName,
                Code = visitor.ReadPhone(person)
            });

        ApiResponse<bool> completed = await visitor.PostAsync<bool>("/api/auth/password-reset/complete", new CompletePasswordResetCommand
        {
            ResetToken = ticket.Data.ResetToken,
            NewPassword = newPassword,
            ConfirmPassword = newPassword
        });

        Assert.Equal(HttpStatusCode.OK, completed.Status);
    }

    // Token üç parçadır: başlık.içerik.imza. İçerik şifreli değildir, herkes okuyup değiştirebilir; koruyan imzadır.
    private static string ReplaceRole(string token, string oldRole, string newRole)
    {
        string[] parts = token.Split('.');
        string content = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(parts[1]));
        string changed = content.Replace($"\"{oldRole}\"", $"\"{newRole}\"");
        Assert.NotEqual(content, changed);

        parts[1] = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(changed));
        return string.Join('.', parts);
    }
}