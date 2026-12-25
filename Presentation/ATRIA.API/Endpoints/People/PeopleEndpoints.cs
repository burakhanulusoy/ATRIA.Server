using ATRIA.API.Authorization;
using ATRIA.API.Extensions;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ATRIA.API.Endpoints.People;

// Kişiler (Şirket yönetimi > Kişiler). Sadece Müdür ve İK.
public static class PeopleEndpoints
{
    public static void MapPeopleEndpoints(this IEndpointRouteBuilder app)
    {
        var people = app.MapGroup("/api/people")
            .WithTags("People")
            .RequireAuthorization(Policies.ManagerOrHumanResources);

        // POST /api/people/drafts : yeni kişi taslağı
        people.MapPost("/drafts", async (CreatePersonDraftCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/people/{id}/personal-info : kişisel bilgiler sayfası
        people.MapGet("/{id:guid}/personal-info", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetPersonalInfoQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/people/personal-info : kişisel bilgileri güncelle (Id gövdede; departmanlardaki gibi)
        people.MapPut("/personal-info", async (UpdatePersonalInfoCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/people/{id}/photo : fotoğraf yükle veya değiştir (form-data, alan adı "file")
        people.MapPut("/{id:guid}/photo", async (Guid id, IFormFile file, IMediator mediator, CancellationToken cancellationToken) =>
        {
            // OpenReadStream: dosyanın içeriğini okuyan akış. "await using": iş bitince kapatılır.
            await using Stream content = file.OpenReadStream();

            var command = new UploadProfilePhotoCommand(id, content, file.ContentType, file.Length);
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        })
        // .NET, dosya alan endpoint'lere otomatik olarak CSRF (antiforgery) koruması ister.
        // Bu koruma çerez ile giriş yapılan sitelere karşı saldırılar içindir. Biz JWT'yi Authorization başlığında
        // gönderiyoruz; başka bir site bu başlığı bizim adımıza ekleyemez, o yüzden burada gerekmez.
        .DisableAntiforgery();

        // DELETE /api/people/{id}/photo : fotoğrafı kaldır (Angular baş harfleri gösterir)
        people.MapDelete("/{id:guid}/photo", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new RemoveProfilePhotoCommand(id), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/people/{id}/work-info : iş bilgileri sayfası (+ işlemi yapanın verebileceği roller)
        people.MapGet("/{id:guid}/work-info", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetWorkInfoQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // PUT /api/people/work-info : iş bilgilerini kaydet (sadece taslak)
        people.MapPut("/work-info", async (UpdateWorkInfoCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/people/{id}/documents : güncel belgeler + zorunlu belge özeti
        people.MapGet("/{id:guid}/documents", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetEmployeeDocumentsQuery(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/people/{id}/documents : belge yükle ya da değiştir (form-data: file, type, expiresOn)
        // [FromForm]: bu değerler JSON gövdeden değil, form alanlarından okunur (dosyayla birlikte gönderildikleri için)
        people.MapPost("/{id:guid}/documents", async (
            Guid id,
            IFormFile file,
            [FromForm] DocumentType type,
            [FromForm] DateOnly? expiresOn,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            await using Stream content = file.OpenReadStream();

            var command = new UploadEmployeeDocumentCommand(id, type, expiresOn, content, file.FileName, file.ContentType, file.Length);
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        })
        .DisableAntiforgery();   // JWT kullanıyoruz; fotoğraf endpoint'indeki açıklamayla aynı

        // GET /api/people/{id}/documents/{documentId}/link : 5 dakikalık açma bağlantısı
        people.MapGet("/{id:guid}/documents/{documentId:guid}/link", async (Guid id, Guid documentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new GetEmployeeDocumentLinkQuery(id, documentId), cancellationToken);
            return response.ToHttpResult();
        });

        // DELETE /api/people/{id}/documents/{documentId} : isteğe bağlı belgeyi sil
        people.MapDelete("/{id:guid}/documents/{documentId:guid}", async (Guid id, Guid documentId, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new DeleteEmployeeDocumentCommand(id, documentId), cancellationToken);
            return response.ToHttpResult();
        });


        // POST /api/people/{id}/activate : "Kişiyi ekle ve e-posta gönder"
        people.MapPost("/{id:guid}/activate", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ActivatePersonCommand(id), cancellationToken);
            return response.ToHttpResult();
        });


        // GET /api/people?search=&departmentId=&role=&status=&page=&pageSize=
        // [AsParameters]: query string'deki her değer GetPeopleQuery'nin aynı adlı alanına yazılır
        people.MapGet("", async ([AsParameters] GetPeopleQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToHttpResult();
        });


        // PUT /api/people/department : departman değiştir (gövde: userId, departmentId)
        people.MapPut("/department", async (ChangeDepartmentCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command, cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/people/{id}/resend-password : geçici şifreyi yeniden gönder. Müdürde 403: onunkini uygulama sahibi gönderir.
        people.MapPost("/{id:guid}/resend-password", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new ResendTemporaryPasswordCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // POST /api/people/{id}/reopen   gövde: { "departmentId": null, "phoneNumber": null }
        // NE YAPAR: Kapatılan hesabı yeniden açar, yeni geçici şifre e-postayla gider. departmentId boşsa eski departmanına döner;
        //           o departman silindiyse 409, yeni departman seçilmeli. Departman yöneticisiydiyse Çalışan olarak döner.
        //           Eski numarası başkasına verildiyse 409 (propertyName: PhoneNumber), yeni numara gönderilmeli.
        // KİM: Müdür ve İK; İK hesabını sadece müdür.
        // ANGULAR: Kişiler'de kapalı kişinin menüsünde "Hesabı yeniden aç".
        // CEVAP: geçici şifrenin gittiği e-posta adresi
        people.MapPost("/{id:guid}/reopen", async (Guid id, ReopenAccountCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(command with { UserId = id }, cancellationToken);
            return response.ToHttpResult();
        });



        // POST /api/people/{id}/close : hesabı kapat. Bekleyen izin talepleri ve başlamamış izinleri de iptal olur (cancelledLeaveCount).
        // (DELETE değil POST: kayıt silinmiyor, durumu değişiyor)
        people.MapPost("/{id:guid}/close", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(new CloseAccountCommand(id), cancellationToken);
            return response.ToHttpResult();
        });

        // GET /api/people/export : filtreye uyan kişiler, kurumsal biçimli Excel dosyası olarak
        people.MapGet("/export", async ([AsParameters] ExportPeopleQuery query, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var response = await mediator.Send(query, cancellationToken);
            return response.ToFileResult();   // Hata varsa JSON hata cevabı, yoksa dosya
        });

    }
}