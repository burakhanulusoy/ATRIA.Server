using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Application katmanı ASP.NET'in IFormFile tipini tanımaz (web'e bağımlı olmasın).
// Endpoint dosyayı açar ve sadece içeriği (Stream), türünü ve boyutunu gönderir.
// Dönüş: yeni fotoğrafın imzalı adresi; Angular hemen gösterir.
public record UploadProfilePhotoCommand(
    Guid UserId,
    Stream Content,
    string ContentType,
    long SizeInBytes) : IRequest<BaseResult<string>>;