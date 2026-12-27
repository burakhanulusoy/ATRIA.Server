using ATRIA.Application.Base;
using ATRIA.Application.Features.AuditLogs.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using System.Net;

namespace ATRIA.IntegrationTests.People;

// Özlük belgeleri (kimlik, diploma, sağlık raporu): KVKK açısından en hassas dosyalar
public class EmployeeDocumentTests(AtriaFixture atria)
{
    private const string Pdf = "application/pdf";

    private static readonly byte[] PdfFile = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];       // %PDF-1.7
    private static readonly byte[] ProgramFile = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00];   // MZ: Windows programı (.exe)

    [Fact]
    public async Task Document_OpensOnlyForItsOwnerAndOwnHumanResources()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson owner = await company.AddPersonAsync();
        Visitor ownerVisitor = await atria.LogInAsync(owner);
        Visitor colleague = await atria.LogInAsync(await company.AddPersonAsync(loginName: "ayse.kaya"));
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        TestCompany otherCompany = await atria.CreateCompanyAsync();
        Visitor stranger = await atria.LogInAsync(await otherCompany.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        Guid documentId = (await UploadAsync(humanResources, owner, PdfFile)).Data;
        string humanResourcesPath = LinkPath(owner, documentId);
        string ownProfilePath = $"/api/profile/documents/{documentId}/link";

        Assert.Equal(HttpStatusCode.OK, await humanResources.OpenAsync(humanResourcesPath));
        Assert.Equal(HttpStatusCode.OK, await ownerVisitor.OpenAsync(ownProfilePath));

        // İş arkadaşı İK'nın sayfasını açamaz; belgenin kimliğini kendi profil adresine yazarsa da bulamaz (IDOR)
        Assert.Equal(HttpStatusCode.Forbidden, await colleague.OpenAsync(humanResourcesPath));
        Assert.Equal(HttpStatusCode.NotFound, await colleague.OpenAsync(ownProfilePath));

        Assert.Equal(HttpStatusCode.NotFound, await stranger.OpenAsync(humanResourcesPath));
    }

    [Fact]
    public async Task ProgramDisguisedAsPdf_IsRejected_AndNeverStored()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson owner = await company.AddPersonAsync();
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        ApiResponse<Guid> response = await UploadAsync(humanResources, owner, ProgramFile);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.False(atria.Api.Documents.HasFileOf(owner.Id));
    }

    [Fact]
    public async Task OpeningADocument_IsWrittenToTheAuditLog()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson owner = await company.AddPersonAsync();
        TestPerson humanResourcesPerson = await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara");
        Visitor ownerVisitor = await atria.LogInAsync(owner);
        Visitor humanResources = await atria.LogInAsync(humanResourcesPerson);
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));

        Guid documentId = (await UploadAsync(humanResources, owner, PdfFile)).Data;
        await ownerVisitor.OpenAsync($"/api/profile/documents/{documentId}/link");   // Kendi belgesi: kayda girmez
        await humanResources.OpenAsync(LinkPath(owner, documentId));

        ApiResponse<PagedResult<AuditLogListItemResult>> log =
            await manager.GetAsync<PagedResult<AuditLogListItemResult>>($"/api/audit-logs?targetId={owner.Id}");

        AuditLogListItemResult opening = Assert.Single(
            log.Data.Items, item => item.EventCode == AuditEvents.EmployeeDocumentViewed.Code);
        Assert.Equal(humanResourcesPerson.Id, opening.ActorUserId);
    }

    private static Task<ApiResponse<Guid>> UploadAsync(Visitor visitor, TestPerson owner, byte[] file)
    {
        return visitor.UploadAsync<Guid>(
            $"/api/people/{owner.Id}/documents", file, "diploma.pdf", Pdf, "type", nameof(DocumentType.Diploma));
    }

    private static string LinkPath(TestPerson owner, Guid documentId)
    {
        return $"/api/people/{owner.Id}/documents/{documentId}/link";
    }
}