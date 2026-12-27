using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Assistant.Results;
using ATRIA.Domain.Constants;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Ai;

// Yapay zekâya ne zaman ve ne gönderilir? Yanlış giden istek para harcar ya da kişisel veriyi dışarı çıkarır.
public class AiUsageRulesTests(AtriaFixture atria)
{
    private const decimal MonthlyLimit = 25;   // Standart paketin aylık hakkı (dolar)

    [Fact]
    public async Task CompanyWithoutManagerConsent_SendsNothingToAi()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        await company.EnableAiAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));

        ApiResponse<AssistantAnswerResult> before = await AskAsync(employee, "Onaydan önce sorulan soru");
        Assert.Equal(HttpStatusCode.Conflict, before.Status);
        Assert.Null(atria.Api.Ai.FindReceivedText("Onaydan önce"));

        // Müdür yazıyı kabul edince aynı kişi sorabiliyor
        await manager.PostAsync<object>("/api/company/ai/consent", new DecideAiConsentCommand(true, AiConsentNotice.CurrentVersion));

        ApiResponse<AssistantAnswerResult> after = await AskAsync(employee, "Onaydan sonra sorulan soru");
        Assert.Equal(HttpStatusCode.OK, after.Status);
        Assert.NotNull(atria.Api.Ai.FindReceivedText("Onaydan sonra"));
    }

    [Fact]
    public async Task CompanyOverItsMonthlyLimit_SendsNothingToAi()
    {
        TestCompany company = await CreateCompanyWithAiAsync();
        await company.SpendOnAiAsync(MonthlyLimit);
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());

        ApiResponse<AssistantAnswerResult> answer = await AskAsync(employee, "Hak dolduktan sonra sorulan soru");

        Assert.Equal(HttpStatusCode.Conflict, answer.Status);
        Assert.Contains("bu ay kapalı", answer.ErrorMessage);   // Sebep gerçekten sınır mı?
        Assert.Null(atria.Api.Ai.FindReceivedText("Hak dolduktan sonra"));
    }

    [Fact]
    public async Task SpendingOfOneCompany_DoesNotUseUpTheLimitOfAnother()
    {
        // Yapay zekâ tablolarında otomatik şirket süzgeci yok, koşul elle yazılıyor: unutulursa bu test kalır
        TestCompany spender = await CreateCompanyWithAiAsync();
        await spender.SpendOnAiAsync(MonthlyLimit);

        TestCompany company = await CreateCompanyWithAiAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());

        ApiResponse<AssistantAnswerResult> answer = await AskAsync(employee, "Diğer şirketin hakkı doluyken sorulan soru");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
    }

    [Fact]
    public async Task NationalId_IsHiddenBeforeItReachesAi()
    {
        const string nationalId = "10000000146";   // Herkesin kullandığı deneme numarası
        TestCompany company = await CreateCompanyWithAiAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());

        await AskAsync(employee, $"Dilekçeme ekle, kimlik numaram {nationalId}");

        string? receivedText = atria.Api.Ai.FindReceivedText("Dilekçeme ekle");
        Assert.NotNull(receivedText);
        Assert.Contains("[gizli numara 1]", receivedText);
        Assert.DoesNotContain(nationalId, receivedText);
    }

    // Uygulama sahibi açmış, müdürü kabul etmiş: yapay zekâ çalışıyor
    private async Task<TestCompany> CreateCompanyWithAiAsync()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        await company.EnableAiAsync(acceptedBy: await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        return company;
    }

    private static Task<ApiResponse<AssistantAnswerResult>> AskAsync(Visitor visitor, string text)
    {
        return visitor.PostAsync<AssistantAnswerResult>("/api/assistant/questions", new { text });
    }
}