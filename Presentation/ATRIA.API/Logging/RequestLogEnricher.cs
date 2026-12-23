using ATRIA.Application.Constants;
using Serilog.Core;
using Serilog.Events;
using System.Security.Claims;

namespace ATRIA.API.Logging;

// İstek sırasında yazılan HER log satırına istek kodunu, kişinin ve şirketin Id'sini ekler; handler'lar bunu bilmez.
// KVKK: sadece Id yazılır; ad, e-posta, telefon ve istek içeriği yazılmaz.
// Arka plan işlerinde (Hangfire) istek yoktur, bu alanlar eklenmez.
public class RequestLogEnricher(IHttpContextAccessor httpContextAccessor) : ILogEventEnricher
{
    public const string RequestCodeName = "RequestCode";
    public const string UserIdName = "UserId";
    public const string CompanyIdName = "CompanyId";

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        HttpContext? httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return;
        }

        Add(RequestCodeName, httpContext.TraceIdentifier);
        Add(UserIdName, httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier));
        Add(CompanyIdName, httpContext.User.FindFirstValue(ClaimNames.CompanyId));

        // IfAbsent: log satırının kendisi {UserId} yazdıysa ("Bildirim gönderilemedi. Kişi: ...") onunki kalır
        void Add(string name, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(name, value));
            }
        }
    }
}