using ATRIA.Application.Constants;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Leaves;

// Aynı anda gelen istekler izin hesabını bozamaz. Hepsi kilitte (LeaveLocks) sırayla işlenir.
public class LeaveBalanceTests(AtriaFixture atria)
{
    private const string LeavesPath = "/api/leaves";

    [Fact]
    public async Task ClickingSendFiveTimes_CreatesOneLeave()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());
        DateOnly day = TestDates.NextMonday();

        ApiResponse<LeaveRequestResult>[] answers = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => RequestAsync(employee, day, day)));

        Assert.Single(answers, answer => answer.Status == HttpStatusCode.OK);
        Assert.Equal(4, answers.Count(answer => answer.Status == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task TwoRequestsAtTheSameMoment_CannotExceedTheBalance()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor employee = await atria.LogInAsync(await company.AddPersonAsync());

        // Gelecek yılın hakkı 14 gün, bu yıldan da 14 gün devrediyor: 28 gün. İki sekmeden 15'er gün isteniyor.
        DateOnly march = TestDates.MondayOfNextYear(3);
        DateOnly june = TestDates.MondayOfNextYear(6);
        ApiResponse<LeaveRequestResult>[] answers = await Task.WhenAll(
            RequestAsync(employee, march, march.AddDays(18)),
            RequestAsync(employee, june, june.AddDays(18)));

        Assert.Single(answers, answer => answer.Status == HttpStatusCode.OK);
        ApiResponse<LeaveRequestResult> refused = Assert.Single(answers, answer => answer.Status == HttpStatusCode.BadRequest);
        Assert.Contains("bakiyeniz yetersiz", refused.ErrorMessage);
    }

    [Fact]
    public async Task TwoCorrectionsAtTheSameMoment_CannotMakeTheBalanceNegative()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson employee = await company.AddPersonAsync();
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        // 14 günden 10 düşülecek; İK düğmeye iki kez bastı
        var correction = new { userId = employee.Id, year = AppTimeZone.TodayInTurkey().Year, days = -10, reason = "Eski izin eklendi" };
        ApiResponse<LeaveBalanceResult>[] answers = await Task.WhenAll(
            humanResources.PostAsync<LeaveBalanceResult>($"{LeavesPath}/balance-adjustments", correction),
            humanResources.PostAsync<LeaveBalanceResult>($"{LeavesPath}/balance-adjustments", correction));

        Assert.Single(answers, answer => answer.Status == HttpStatusCode.OK);
        Assert.Single(answers, answer => answer.Status == HttpStatusCode.BadRequest);
    }

    private static Task<ApiResponse<LeaveRequestResult>> RequestAsync(Visitor visitor, DateOnly startDate, DateOnly endDate)
    {
        return visitor.PostAsync<LeaveRequestResult>(LeavesPath, new { type = LeaveType.Annual, startDate, endDate });
    }
}