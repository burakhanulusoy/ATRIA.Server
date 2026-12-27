using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Leaves;

public class LeaveDecisionTests(AtriaFixture atria)
{
    [Fact]
    public async Task TwoDecisionsAtTheSameMoment_OnlyOneIsSaved()
    {
        // İki İK aynı talebi aynı anda açtı: biri onaylıyor, diğeri reddediyor (race condition)
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());
        Visitor first = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));
        Visitor second = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "ece.demir"));

        DateOnly day = TestDates.NextMonday();
        ApiResponse<LeaveRequestResult> leave = await employee.PostAsync<LeaveRequestResult>(
            "/api/leaves", new { type = LeaveType.Annual, startDate = day, endDate = day });
        string path = $"/api/leaves/{leave.Data.Id}";

        ApiResponse<LeaveRequestResult>[] decisions = await Task.WhenAll(
            first.PostAsync<LeaveRequestResult>($"{path}/approve"),
            second.PostAsync<LeaveRequestResult>($"{path}/reject", new { reason = "O gün teslim var" }));

        // Geç kalana "bu kayıt değişti" denir, ilk karar ezilmez
        Assert.Single(decisions, decision => decision.Status == HttpStatusCode.OK);
        Assert.Single(decisions, decision => decision.Status == HttpStatusCode.Conflict);
    }
}