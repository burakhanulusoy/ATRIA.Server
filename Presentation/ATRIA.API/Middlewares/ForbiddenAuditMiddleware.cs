using ATRIA.API.Security;
using ATRIA.Application.Constants;

namespace ATRIA.API.Middlewares;

// Giriş yapmış birine dönen HER 403'ü işlem kaydına yazar: yetki kuralından (policy) gelen de,
// handler'ın döndüğü de (BaseResult.Forbidden). Program.cs'te UseAuthorization'dan ÖNCE durur ki ikisini de görsün.
// İlk giriş token'ı (KVKK onayı ya da şifre bekleyen) her yerde 403 alır; bu bir saldırı değil, kaydedilmez.
// Giriş yapılmamış 403'ler (askıdaki şirket, kapatılmış hesap) giriş kayıtlarında zaten var.
public class ForbiddenAuditMiddleware(RequestDelegate next, SecurityEventRecorder recorder)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (context.Response.StatusCode != StatusCodes.Status403Forbidden)
        {
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true || context.User.HasClaim(ClaimNames.SetupRequired, "true"))
        {
            return;
        }

        await recorder.RecordForbiddenAsync(context);
    }
}