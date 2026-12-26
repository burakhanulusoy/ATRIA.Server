using ATRIA.API.Endpoints.Admin;
using ATRIA.API.Endpoints.Assistant;
using ATRIA.API.Endpoints.AuditLogs;
using ATRIA.API.Endpoints.Auth;
using ATRIA.API.Endpoints.Calls;
using ATRIA.API.Endpoints.CompanySettings;
using ATRIA.API.Endpoints.Departments;
using ATRIA.API.Endpoints.Dev;
using ATRIA.API.Endpoints.Leaves;
using ATRIA.API.Endpoints.Meetings;
using ATRIA.API.Endpoints.Messaging;
using ATRIA.API.Endpoints.Notifications;
using ATRIA.API.Endpoints.Office;
using ATRIA.API.Endpoints.People;
using ATRIA.API.Endpoints.Profile;
using ATRIA.API.Endpoints.Reports;
using ATRIA.API.Endpoints.Support;
using ATRIA.API.Endpoints.WorkTasks;

namespace ATRIA.API.Registrations;

// Bütün endpoint gruplarını tek yerden kaydeder. Program.cs sadece app.MapAllEndpoints() der.
// Yeni bir modül eklenince (izinler, görevler...) satırı buraya eklenecek. ZenBlog'daki yapının aynısı.
public static class EndpointRegistrations
{
    public static void MapAllEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapDepartmentEndpoints();
        app.MapAuthEndpoints();
        app.MapPeopleEndpoints();
        app.MapCompanySettingsEndpoints();
        app.MapCompanyAiEndpoints();

        app.MapMessageRetentionEndpoints();

        app.MapOfficeEndpoints();
        app.MapMessagingEndpoints();
        app.MapLeaveEndpoints();
        app.MapWorkTaskEndpoints();

        app.MapMeetingEndpoints();
        app.MapMeetingNotesEndpoints();
        app.MapMeetingSummaryEndpoints();

        app.MapCallEndpoints();
        app.MapReportEndpoints();
        app.MapAuditLogEndpoints();
        app.MapProfileEndpoints();
        app.MapAdminEndpoints();
        app.MapAdminAiEndpoints();
        app.MapSupportEndpoints();

        app.MapAssistantEndpoints();
        app.MapNotificationEndpoints();


        // Sadece geliştirmede: örnek veri üretme ve silme (/api/dev). Canlıda tanımlanmaz.
        if (app.ServiceProvider.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
        {
            app.MapDevEndpoints();
            app.MapDevAssistantEndpoints();
            app.MapDevAiEndpoints();
            app.MapDevMeetingNotesEndpoints();

            app.MapDevMeetingSummaryEndpoints();
            app.MapDevLoadTestEndpoints();
        }

    }

}