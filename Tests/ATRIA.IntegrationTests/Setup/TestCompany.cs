using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.IntegrationTests.Setup;

// Bir testin kendi şirketi ve duyuru kanalı
public sealed class TestCompany(AtriaApi api, Company company, Guid channelId)
{
    public Guid Id { get { return company.Id; } }
    public string Code { get { return company.Code; } }
    public Guid ChannelId { get { return channelId; } }

    public Task<TestPerson> AddPersonAsync(
        string role = RoleNames.Employee, string loginName = "ahmet.yilmaz", AccountStatus status = AccountStatus.Active)
    {
        return TestPeople.CreateAsync(api, company, role, loginName, status);
    }
}