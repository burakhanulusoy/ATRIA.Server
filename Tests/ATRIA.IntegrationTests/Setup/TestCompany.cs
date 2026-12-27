using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.IntegrationTests.Setup;

// Bir testin kendi şirketi ve duyuru kanalı
public sealed class TestCompany(AtriaApi api, Company company, Guid channelId)
{
    public Guid Id { get { return company.Id; } }
    public string Code { get { return company.Code; } }
    public string Name { get { return company.Name; } }
    public Guid ChannelId { get { return channelId; } }

    public Task<TestPerson> AddPersonAsync(
        string role = RoleNames.Employee, string loginName = "ahmet.yilmaz", AccountStatus status = AccountStatus.Active)
    {
        return TestPeople.CreateAsync(api, company, role, loginName, status);
    }

    // ---------- YAPAY ZEKÂ ----------

    // Uygulama sahibi yapay zekâyı bu şirkete açtı. acceptedBy: yazıyı kabul eden müdür; boşsa henüz kabul eden yok.
    public async Task EnableAiAsync(TestPerson? acceptedBy = null)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        context.CompanyAiSettings.Add(new CompanyAiSetting { CompanyId = Id, EnabledAt = DateTime.UtcNow });
        if (acceptedBy is not null)
        {
            context.AiConsents.Add(new AiConsent
            {
                CompanyId = Id,
                UserId = acceptedBy.Id,
                UserName = acceptedBy.LoginName,
                Decision = AiConsentDecision.Accepted,
                NoticeVersion = AiConsentNotice.CurrentVersion
            });
        }

        await context.SaveChangesAsync();
    }

    // Şirket bu ay yapay zekâya bu kadar dolar harcadı
    public async Task SpendOnAiAsync(decimal usd)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        context.AiUsageRecords.Add(new AiUsageRecord
        {
            CompanyId = Id,
            CreatedAt = DateTime.UtcNow,
            Job = AiJob.Assistant,
            Model = "test",
            ApiKeyName = "Test anahtarı",
            CostUsd = usd
        });
        await context.SaveChangesAsync();
    }
}