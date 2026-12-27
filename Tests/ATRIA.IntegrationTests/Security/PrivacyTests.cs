using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Features.Support.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace ATRIA.IntegrationTests.Security;

// Yetkisi yüksek olanın bile göremeyeceği ya da değiştiremeyeceği şeyler
public class PrivacyTests(AtriaFixture atria)
{
    [Fact]
    public async Task DirectMessage_IsReadOnlyByItsTwoPeople_AndStoredEncrypted()
    {
        const string text = "Bu mesaj sadece ikimizin";
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson receiver = await company.AddPersonAsync(loginName: "ayse.kaya");
        Visitor sender = await atria.LogInAsync(await company.AddPersonAsync());
        Visitor receiversTab = await atria.LogInAsync(receiver);
        Visitor manager = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.Manager, "selim.erturk"));

        Guid conversationId = (await sender.PostAsync<Guid>("/api/conversations/direct", new { userId = receiver.Id })).Data;
        string path = $"/api/conversations/{conversationId}/messages";
        await sender.PostAsync<MessageResult>(path, new { content = text });

        ApiResponse<MessagesPageResult> received = await receiversTab.GetAsync<MessagesPageResult>(path);
        Assert.Equal(text, Assert.Single(received.Data.Messages).Content);
        Assert.Equal(HttpStatusCode.NotFound, await manager.OpenAsync(path));   // Müdür bile okuyamaz

        // Veritabanını açıp bakan da okuyamaz
        await atria.Api.UseAsync<AppDbContext>(async context =>
        {
            Message stored = await context.Messages.IgnoreQueryFilters().SingleAsync(m => m.ConversationId == conversationId);
            Assert.True(stored.IsEncrypted);
            Assert.DoesNotContain(text, stored.Content);
        });
    }

    [Fact]
    public async Task InternalSupportNote_IsNeverSeenByTheCustomer()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        Visitor customer = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));
        Visitor owner = await atria.LogInAsync(await atria.AddOwnerAsync());

        ApiResponse<SupportTicketCreatedResult> ticket = await customer.PostAsync<SupportTicketCreatedResult>("/api/support/tickets", new
        {
            topic = SupportTopic.TechnicalProblem,
            title = "Rapor açılmıyor",
            description = "Kasım ayı raporu açılırken hata veriyor.",
            includeDevice = false
        });
        ApiResponse<SupportAdminTicketResult> withNote = await owner.PostAsync<SupportAdminTicketResult>(
            $"/api/admin/support/tickets/{ticket.Data.Id}/notes", new { content = "Müşteriye söylemeden önce bakılacak" });
        Assert.Contains(withNote.Data.Messages, message => message.Kind == SupportMessageKind.InternalNote);

        ApiResponse<SupportTicketDetailResult> seen = await customer.GetAsync<SupportTicketDetailResult>($"/api/support/tickets/{ticket.Data.Id}");
        Assert.Equal(SupportMessageKind.Customer, Assert.Single(seen.Data.Messages).Kind);
    }

    [Fact]
    public async Task AuditLog_CannotBeChangedOrDeleted()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        await new Visitor(atria.Api).SendPasswordAsync(person, "Yanlis1234");   // Kayda düşecek bir olay

        await atria.Api.UseAsync<AppDbContext>(async context =>
        {
            AuditLog record = await context.AuditLogs.IgnoreQueryFilters().SingleAsync(log => log.TargetId == person.Id);

            record.Summary = "Hiçbir şey olmadı";
            await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync(CancellationToken.None));

            context.AuditLogs.Remove(record);
            await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync(CancellationToken.None));
        });
    }
}