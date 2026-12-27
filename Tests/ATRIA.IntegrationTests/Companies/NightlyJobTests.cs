using ATRIA.Application.Constants;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Application.Features.Companies.Jobs;
using ATRIA.Application.Features.MessageRetention.Jobs;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.IntegrationTests.Setup;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ATRIA.IntegrationTests.Companies;

// Gece kendi kendine çalışan işler: kimse izlemezken şirket kapatır, mesaj siler. Fazlasını yapmamalılar.
public class NightlyJobTests(AtriaFixture atria)
{
    [Fact]
    public async Task ExpiredCompany_IsSuspended_ButCompanyInGracePeriodKeepsWorking()
    {
        DateOnly lastGraceDay = AppTimeZone.TodayInTurkey().AddDays(-SubscriptionRules.GraceDays);

        TestCompany expired = await atria.CreateCompanyAsync();
        TestPerson expiredPerson = await expired.AddPersonAsync();
        Visitor expiredTab = await atria.LogInAsync(expiredPerson);
        await SetSubscriptionEndAsync(expired, lastGraceDay.AddDays(-1));

        TestCompany late = await atria.CreateCompanyAsync();
        Visitor lateTab = await atria.LogInAsync(await late.AddPersonAsync());
        await SetSubscriptionEndAsync(late, lastGraceDay);

        await atria.Api.UseAsync<CompanySubscriptionJob>(job => job.RunAsync(CancellationToken.None));

        Assert.Equal(HttpStatusCode.Unauthorized, await expiredTab.OpenAsync("/api/profile"));
        Assert.Equal(HttpStatusCode.Forbidden, (await new Visitor(atria.Api).SendPasswordAsync(expiredPerson)).Status);
        Assert.Equal(HttpStatusCode.OK, await lateTab.OpenAsync("/api/profile"));
    }

    [Fact]
    public async Task ExpiredMessages_AreDeleted_UnlessTheManagerPausedDeletion()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        await AnnounceAsync(manager, company, "Altı yıllık duyuru", ageInYears: 6);
        await AnnounceAsync(manager, company, "Dört yıllık duyuru", ageInYears: 4);   // Varsayılan süre 5 yıl

        // Bu şirkette dava var: müdür silmeyi durdurdu
        TestCompany paused = await atria.CreateCompanyAsync();
        Visitor pausedManager = await atria.LogInAsync(await paused.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        await AnnounceAsync(pausedManager, paused, "Davadaki duyuru", ageInYears: 6);
        await PauseDeletionAsync(paused);

        await atria.Api.UseAsync<MessageRetentionJob>(job => job.RunAsync(CancellationToken.None));

        Assert.Equal("Dört yıllık duyuru", Assert.Single(await ReadChannelAsync(manager, company)).Content);
        Assert.Equal("Davadaki duyuru", Assert.Single(await ReadChannelAsync(pausedManager, paused)).Content);
    }

    // ---------- YARDIMCILAR ----------

    private Task SetSubscriptionEndAsync(TestCompany company, DateOnly endDate)
    {
        return atria.Api.UseAsync<AppDbContext>(context => context.Companies
            .Where(c => c.Id == company.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.SubscriptionEndDate, endDate)));
    }

    // Duyuruyu bugün yazar, sonra tarihini geriye alır
    private async Task AnnounceAsync(Visitor manager, TestCompany company, string text, int ageInYears)
    {
        ApiResponse<MessageResult> message = await manager.PostAsync<MessageResult>(ChannelPath(company), new { content = text });
        Guid messageId = message.Data.Id;
        DateTime writtenAt = DateTime.UtcNow.AddYears(-ageInYears);

        await atria.Api.UseAsync<AppDbContext>(context => context.Messages
            .IgnoreQueryFilters()
            .Where(m => m.Id == messageId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.CreatedAt, writtenAt)));
    }

    private Task PauseDeletionAsync(TestCompany company)
    {
        return atria.Api.UseAsync<AppDbContext>(context =>
        {
            context.MessageRetentionPolicies.Add(new MessageRetentionPolicy { CompanyId = company.Id, PausedAt = DateTime.UtcNow });
            return context.SaveChangesAsync();
        });
    }

    private static async Task<IReadOnlyList<MessageResult>> ReadChannelAsync(Visitor visitor, TestCompany company)
    {
        return (await visitor.GetAsync<MessagesPageResult>(ChannelPath(company))).Data.Messages;
    }

    private static string ChannelPath(TestCompany company)
    {
        return $"/api/conversations/{company.ChannelId}/messages";
    }
}