using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.CompanySettings.Commands;
using ATRIA.Application.Features.CompanySettings.Queries;
using MediatR;

namespace ATRIA.API.Endpoints.CompanySettings;

// Şirket yönetimi > Şirket bilgileri. Grup Müdür + İK'ya açık; müdüre özel işlemler handler'da kontrol edilir.
public static class CompanySettingsEndpoints
{
    public static void MapCompanySettingsEndpoints(this IEndpointRouteBuilder app)
    {
        var company = app.MapGroup("/api/company")
            .WithTags("Company")
            .RequireAuthorization(Policies.ManagerOrHumanResources);

        // GET /api/company/settings
        company.MapGet("/settings", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetCompanySettingsQuery(), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/company/settings : müdür, bütün bölümler
        company.MapPut("/settings", async (UpdateCompanySettingsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/company/leave-settings : müdür ve İK, sadece izin ayarları
        company.MapPut("/leave-settings", async (UpdateLeaveSettingsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/company/logo : form-data, alan adı "file"
        company.MapPut("/logo", async (IFormFile file, IMediator mediator, CancellationToken cancellationToken) =>
        {
            await using Stream content = file.OpenReadStream();
            var response = await mediator.Send(new UploadCompanyLogoCommand(content, file.ContentType, file.Length), cancellationToken);
            return response.ToHttpResult();
        })
        .DisableAntiforgery();   // JWT kullanıyoruz (fotoğraf endpoint'indeki açıklama)

        // DELETE /api/company/logo
        company.MapDelete("/logo", async (IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveCompanyLogoCommand(), cancellationToken);
            return response.ToHttpResult();
        });






        // PUT /api/company/report-settings : müdür ve İK, sadece rapor ayarları
        company.MapPut("/report-settings", async (UpdateReportSettingsCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });










    }
}