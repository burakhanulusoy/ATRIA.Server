using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Security;

// Kim hangi sayfayı açabilir? (RBAC: role-based access control)
public class RoleTests(AtriaFixture atria)
{
    private const string OwnLeaves = "/api/leaves/mine";
    private const string People = "/api/people";
    private const string AuditLogs = "/api/audit-logs";
    private const string AdminPanel = "/api/admin/companies";

    [Theory]
    [InlineData(RoleNames.Employee, OwnLeaves, HttpStatusCode.OK)]
    [InlineData(RoleNames.Employee, People, HttpStatusCode.Forbidden)]
    [InlineData(RoleNames.Employee, AuditLogs, HttpStatusCode.Forbidden)]
    [InlineData(RoleNames.Employee, AdminPanel, HttpStatusCode.Forbidden)]
    [InlineData(RoleNames.HumanResources, People, HttpStatusCode.OK)]
    [InlineData(RoleNames.HumanResources, AuditLogs, HttpStatusCode.Forbidden)]   // İşlem kaydını sadece müdür görür
    [InlineData(RoleNames.HumanResources, AdminPanel, HttpStatusCode.Forbidden)]
    [InlineData(RoleNames.Manager, People, HttpStatusCode.OK)]
    [InlineData(RoleNames.Manager, AuditLogs, HttpStatusCode.OK)]
    [InlineData(RoleNames.Manager, AdminPanel, HttpStatusCode.Forbidden)]
    [InlineData(RoleNames.AppOwner, AdminPanel, HttpStatusCode.OK)]
    [InlineData(RoleNames.AppOwner, People, HttpStatusCode.Forbidden)]            // Uygulama sahibi şirketlerin içini göremez
    [InlineData(RoleNames.AppOwner, AuditLogs, HttpStatusCode.Forbidden)]
    public async Task Page_OpensOnlyForItsRoles(string role, string path, HttpStatusCode expected)
    {
        TestPerson person = await CreatePersonAsync(role);
        Visitor visitor = await atria.LogInAsync(person);

        Assert.Equal(expected, await visitor.OpenAsync(path));
    }

    [Fact]
    public async Task Leave_IsApprovedByHumanResources_NotByItsOwner()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        DateOnly day = TestDates.NextMonday();
        ApiResponse<LeaveRequestResult> leave = await employee.PostAsync<LeaveRequestResult>(
            "/api/leaves", new { type = LeaveType.Annual, startDate = day, endDate = day });
        string approvePath = $"/api/leaves/{leave.Data.Id}/approve";

        ApiResponse<LeaveRequestResult> own = await employee.PostAsync<LeaveRequestResult>(approvePath);
        Assert.Equal(HttpStatusCode.Forbidden, own.Status);

        ApiResponse<LeaveRequestResult> approved = await humanResources.PostAsync<LeaveRequestResult>(approvePath);
        Assert.Equal(LeaveStatus.Approved, approved.Data.Status);
    }

    private async Task<TestPerson> CreatePersonAsync(string role)
    {
        if (role == RoleNames.AppOwner)
        {
            return await atria.AddOwnerAsync();
        }

        TestCompany company = await atria.CreateCompanyAsync();
        return await company.AddPersonAsync(role);
    }
}