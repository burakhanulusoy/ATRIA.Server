using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Security;

// Bütün şirketler aynı veritabanında (multi-tenancy): biri diğerinin hiçbir kaydına ulaşamamalı.
// Yabancı şirketten hep YETKİLİ biri (İK, müdür) dener: rolü yettiği hâlde onu durduran tek şey şirket ayrılığı olsun.
// Cevap 403 değil 404: "böyle bir kayıt var ama göremezsin" bile denmez.
public class CompanyIsolationTests(AtriaFixture atria)
{
    [Fact]
    public async Task LeaveRequest_CannotBeSeenOrApprovedByAnotherCompany()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());
        Visitor ownHumanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));
        Visitor stranger = await LogInFromAnotherCompanyAsync(RoleNames.HumanResources);

        DateOnly day = TestDates.NextMonday();
        ApiResponse<LeaveRequestResult> leave = await employee.PostAsync<LeaveRequestResult>(
            "/api/leaves", new { type = LeaveType.Annual, startDate = day, endDate = day });
        string path = $"/api/leaves/{leave.Data.Id}";

        Assert.Equal(HttpStatusCode.OK, await ownHumanResources.OpenAsync(path));
        Assert.Equal(HttpStatusCode.NotFound, await stranger.OpenAsync(path));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync<LeaveRequestResult>($"{path}/approve")).Status);
    }

    [Fact]
    public async Task Person_CannotBeSeenOrClosedByAnotherCompany()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        Visitor personsTab = await atria.LogInAsync(person);
        Visitor ownHumanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));
        Visitor stranger = await LogInFromAnotherCompanyAsync(RoleNames.HumanResources);
        string path = $"/api/people/{person.Id}";

        Assert.Equal(HttpStatusCode.OK, await ownHumanResources.OpenAsync($"{path}/personal-info"));
        Assert.Equal(HttpStatusCode.NotFound, await stranger.OpenAsync($"{path}/personal-info"));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync<object>($"{path}/close")).Status);

        // Hesap kapanmadı: kişi çalışmaya devam ediyor
        Assert.Equal(HttpStatusCode.OK, await personsTab.OpenAsync("/api/profile"));
    }

    [Fact]
    public async Task PeopleList_ShowsOnlyOwnCompany()
    {
        TestCompany otherCompany = await atria.CreateCompanyAsync();
        await otherCompany.AddPersonAsync();

        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson humanResources = await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara");
        Visitor visitor = await atria.LogInAsync(humanResources);

        ApiResponse<PeoplePageResult> people = await visitor.GetAsync<PeoplePageResult>("/api/people");

        PersonListItemResult onlyPerson = Assert.Single(people.Data.Items);
        Assert.Equal(humanResources.Id, onlyPerson.Id);
    }

    [Fact]
    public async Task AuditLog_CannotBeSeenByAnotherCompany()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        Visitor ownManager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        Visitor stranger = await LogInFromAnotherCompanyAsync(RoleNames.Manager);

        // Kayda düşecek bir olay: hatalı giriş
        await new Visitor(atria.Api).SendPasswordAsync(person, "Yanlis1234");
        string listPath = $"/api/audit-logs?targetId={person.Id}";

        ApiResponse<PagedResult<AuditLogListItemResult>> ownList = await ownManager.GetAsync<PagedResult<AuditLogListItemResult>>(listPath);
        AuditLogListItemResult record = Assert.Single(ownList.Data.Items);

        ApiResponse<PagedResult<AuditLogListItemResult>> strangersList = await stranger.GetAsync<PagedResult<AuditLogListItemResult>>(listPath);
        Assert.Empty(strangersList.Data.Items);
        Assert.Equal(HttpStatusCode.NotFound, await stranger.OpenAsync($"/api/audit-logs/{record.Id}"));
    }

    [Fact]
    public async Task Messages_StayInsideTheCompany()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        Visitor employee = await atria.LogInAsync(person);
        Visitor stranger = await LogInFromAnotherCompanyAsync(RoleNames.Manager);
        string channelPath = $"/api/conversations/{company.ChannelId}/messages";

        // Duyuru kanalını şirketteki herkes okur, başka şirketin müdürü ne okuyabilir ne yazabilir
        Assert.Equal(HttpStatusCode.OK, await employee.OpenAsync(channelPath));
        Assert.Equal(HttpStatusCode.NotFound, await stranger.OpenAsync(channelPath));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync<object>(channelPath, new { content = "Merhaba" })).Status);

        // Başka şirketteki birine özel mesaj da başlatılamaz
        ApiResponse<Guid> direct = await stranger.PostAsync<Guid>("/api/conversations/direct", new { userId = person.Id });
        Assert.Equal(HttpStatusCode.NotFound, direct.Status);
    }

    // Yeni bir şirket kurar ve oradaki yetkilinin tarayıcısını açar
    private async Task<Visitor> LogInFromAnotherCompanyAsync(string role)
    {
        TestCompany otherCompany = await atria.CreateCompanyAsync();
        return await atria.LogInAsync(await otherCompany.AddPersonAsync(role));
    }
}