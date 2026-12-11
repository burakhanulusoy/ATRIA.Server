using ATRIA.API.Endpoints.Auth;
using ATRIA.API.Endpoints.Departments;
using ATRIA.API.Endpoints.Dev;
using ATRIA.API.Endpoints.People;

namespace ATRIA.API.Registrations;

// Bütün endpoint gruplarını tek yerden kaydeder. Program.cs sadece app.MapAllEndpoints() der.
// Yeni bir modül eklenince (izinler, görevler...) satırı buraya eklenecek. ZenBlog'daki yapının aynısı.
public static class EndpointRegistrations
{
    public static void MapAllEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapDepartmentEndpoints();
        app.MapAuthEndpoints();
        app.MapDevEndpoints();
        app.MapPeopleEndpoints();
    }

}