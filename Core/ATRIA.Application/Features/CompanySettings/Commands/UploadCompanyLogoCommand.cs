using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.CompanySettings.Commands;

// Dönüş: logonun herkese açık adresi (Angular hemen gösterir)
public record UploadCompanyLogoCommand(
    Stream Content,
    string ContentType,
    long SizeInBytes) : IRequest<BaseResult<string>>;