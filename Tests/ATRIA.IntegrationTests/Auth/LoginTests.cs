using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Auth;

// İki adımlı giriş: şirket kodu + kullanıcı adı + şifre, sonra telefona gelen kod
public class LoginTests(AtriaFixture atria)
{
    [Fact]
    public async Task CorrectPasswordAndCode_OpensSession()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var visitor = new Visitor(atria.Api);

        // Doğru şifre tek başına oturum açmaz, sadece kod ekranını açar
        ApiResponse<LoginResult> firstStep = await visitor.SendPasswordAsync(person);
        Assert.Equal(HttpStatusCode.OK, firstStep.Status);
        Assert.Empty(firstStep.Data.AccessToken);
        Assert.NotNull(firstStep.Data.TwoFactor);

        ApiResponse<LoginResult> secondStep = await visitor.SendCodeAsync(
            firstStep.Data.TwoFactor.LoginTicket, visitor.ReadPhone(person));
        visitor.UseToken(secondStep.Data.AccessToken);

        Assert.Equal(HttpStatusCode.OK, await visitor.OpenAsync("/api/profile"));
    }

    [Fact]
    public async Task WrongPassword_IsRejected_AndSendsNoCode()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();

        ApiResponse<LoginResult> response = await new Visitor(atria.Api).SendPasswordAsync(person, "Yanlis1234");

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Null(atria.Api.Codes.FindLastCode(person.PhoneNumber));
    }

    [Fact]
    public async Task UnknownUser_GetsTheSameAnswerAsWrongPassword()
    {
        // Cevap farklı olsaydı saldırgan hangi kullanıcı adlarının var olduğunu öğrenirdi (user enumeration)
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var visitor = new Visitor(atria.Api);

        ApiResponse<LoginResult> wrongPassword = await visitor.SendPasswordAsync(person, "Yanlis1234");
        ApiResponse<LoginResult> unknownUser = await visitor.SendPasswordAsync(person with { LoginName = "olmayan.kisi" });

        Assert.Equal(wrongPassword.Status, unknownUser.Status);
        Assert.Equal(wrongPassword.ErrorMessage, unknownUser.ErrorMessage);
    }

    [Fact]
    public async Task WrongCode_IsRejected_ButRightCodeStillWorks()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var visitor = new Visitor(atria.Api);

        ApiResponse<LoginResult> firstStep = await visitor.SendPasswordAsync(person);
        string ticket = firstStep.Data.TwoFactor!.LoginTicket;
        string rightCode = visitor.ReadPhone(person);
        string wrongCode = rightCode == "000000" ? "111111" : "000000";

        ApiResponse<LoginResult> wrong = await visitor.SendCodeAsync(ticket, wrongCode);
        Assert.Equal(HttpStatusCode.BadRequest, wrong.Status);
        Assert.Contains("4 deneme", wrong.ErrorMessage);

        ApiResponse<LoginResult> right = await visitor.SendCodeAsync(ticket, rightCode);
        Assert.Equal(HttpStatusCode.OK, right.Status);
    }

    [Fact]
    public async Task LoginTicket_WorksOnlyOnce()
    {
        // Ağı dinleyen biri kodu ve bileti ele geçirse bile aynı isteği tekrar gönderip giremez (replay attack)
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var visitor = new Visitor(atria.Api);

        ApiResponse<LoginResult> firstStep = await visitor.SendPasswordAsync(person);
        string ticket = firstStep.Data.TwoFactor!.LoginTicket;
        string code = visitor.ReadPhone(person);

        ApiResponse<LoginResult> first = await visitor.SendCodeAsync(ticket, code);
        ApiResponse<LoginResult> second = await visitor.SendCodeAsync(ticket, code);

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, second.Status);
    }

    [Fact]
    public async Task FiveWrongPasswords_LockTheAccount()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        var visitor = new Visitor(atria.Api);

        for (int attempt = 0; attempt < 5; attempt++)
        {
            await visitor.SendPasswordAsync(person, "Yanlis1234");
        }

        // Artık doğru şifre de girmez
        ApiResponse<LoginResult> response = await visitor.SendPasswordAsync(person);

        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.Contains("15 dakika", response.ErrorMessage);
    }

    [Fact]
    public async Task SameLoginName_InTwoCompanies_AreSeparateAccounts()
    {
        TestCompany firstCompany = await atria.CreateCompanyAsync();
        TestCompany secondCompany = await atria.CreateCompanyAsync();
        TestPerson first = await firstCompany.AddPersonAsync(loginName: "ayse.kaya");
        TestPerson second = await secondCompany.AddPersonAsync(loginName: "ayse.kaya");
        var visitor = new Visitor(atria.Api);

        // Birinci şirketteki Ayşe'nin şifresi, ikinci şirketin koduyla geçmez
        ApiResponse<LoginResult> mixed = await visitor.SendPasswordAsync(second, first.Password);
        Assert.Equal(HttpStatusCode.Unauthorized, mixed.Status);

        ApiResponse<LoginResult> own = await visitor.SendPasswordAsync(second);
        Assert.Equal(HttpStatusCode.OK, own.Status);
    }

    [Fact]
    public async Task SuspendedCompany_CannotLogIn()
    {
        TestCompany company = await atria.CreateCompanyAsync(CompanyStatus.Suspended);
        TestPerson person = await company.AddPersonAsync();

        ApiResponse<LoginResult> response = await new Visitor(atria.Api).SendPasswordAsync(person);

        Assert.Equal(HttpStatusCode.Forbidden, response.Status);
    }

    [Fact]
    public async Task RequestWithoutBotCheck_IsRejected()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();

        ApiResponse<LoginResult> response = await new Visitor(atria.Api, passesBotCheck: false).SendPasswordAsync(person);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Null(atria.Api.Codes.FindLastCode(person.PhoneNumber));   // Doğru şifreye rağmen SMS harcanmadı
    }
}