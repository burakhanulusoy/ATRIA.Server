using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.Meetings;

// Toplantıya kim girebilir?
public class MeetingAccessTests(AtriaFixture atria)
{
    private const string MeetingsPath = "/api/meetings";

    [Fact]
    public async Task SecretMeeting_DoesNotExistForUninvitedPeople()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson invited = await company.AddPersonAsync(loginName: "ayse.kaya");
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        Guid meetingId = await StartMeetingAsync(manager, MeetingType.Secret, invited);

        // İK bile listede göremez, sayfasını açamaz, giremez. Cevap "yetkin yok" değil "bulunamadı": varlığı da gizlidir.
        ApiResponse<List<LiveMeetingResult>> liveMeetings = await humanResources.GetAsync<List<LiveMeetingResult>>($"{MeetingsPath}/live");
        Assert.Empty(liveMeetings.Data);
        Assert.Equal(HttpStatusCode.NotFound, await humanResources.OpenAsync($"{MeetingsPath}/{meetingId}"));
        Assert.Equal(HttpStatusCode.NotFound, (await JoinAsync(humanResources, meetingId)).Status);
    }

    [Fact]
    public async Task InvitedPerson_GetsOwnJoinTicket()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson invited = await company.AddPersonAsync(loginName: "ayse.kaya");
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        Visitor invitedVisitor = await atria.LogInAsync(invited);

        Guid meetingId = await StartMeetingAsync(manager, MeetingType.Secret, invited);
        ApiResponse<MeetingJoinResult> joined = await JoinAsync(invitedVisitor, meetingId);

        Assert.False(joined.Data.IsWaiting);
        Assert.EndsWith(invited.Id.ToString(), joined.Data.Token);   // Bilet başkasının adına kesilmemiş
    }

    [Fact]
    public async Task RemovedPerson_CannotComeBack()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync(loginName: "ayse.kaya");
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));
        Visitor visitor = await atria.LogInAsync(person);

        Guid meetingId = await StartMeetingAsync(manager, MeetingType.Company, person);
        Assert.Equal(HttpStatusCode.OK, (await JoinAsync(visitor, meetingId)).Status);

        ApiResponse<bool> removed = await manager.PostAsync<bool>($"{MeetingsPath}/{meetingId}/participants/{person.Id}/remove");
        Assert.Equal(HttpStatusCode.OK, removed.Status);

        Assert.Equal(HttpStatusCode.Forbidden, (await JoinAsync(visitor, meetingId)).Status);
    }

    private static async Task<Guid> StartMeetingAsync(Visitor owner, MeetingType type, TestPerson invited)
    {
        ApiResponse<MeetingJoinResult> started = await owner.PostAsync<MeetingJoinResult>(
            MeetingsPath, new { title = "Test toplantısı", type, inviteeIds = new[] { invited.Id } });

        return started.Data.MeetingId;
    }

    private static Task<ApiResponse<MeetingJoinResult>> JoinAsync(Visitor visitor, Guid meetingId)
    {
        return visitor.PostAsync<MeetingJoinResult>($"{MeetingsPath}/{meetingId}/join");
    }
}