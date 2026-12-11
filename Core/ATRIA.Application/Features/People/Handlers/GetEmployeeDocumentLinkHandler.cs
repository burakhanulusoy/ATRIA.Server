using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ATRIA.Application.Features.People.Handlers;

public class GetEmployeeDocumentLinkHandler(
    IRepository<EmployeeDocument> documentRepository,
    IDocumentStorage documentStorage,
    ICurrentUserService currentUser,
    ILogger<GetEmployeeDocumentLinkHandler> logger) : IRequestHandler<GetEmployeeDocumentLinkQuery, BaseResult<DocumentLinkResult>>
{
    public async Task<BaseResult<DocumentLinkResult>> Handle(GetEmployeeDocumentLinkQuery request, CancellationToken cancellationToken)
    {
        // Şirket filtresi otomatik (EmployeeDocument bir CompanyEntity): başka şirketin belgesi bulunamaz.
        // UserId de kontrol ediliyor: adres /people/{ahmet}/documents/{ayşenin-belgesi} şeklinde karıştırılamasın.
        // Geçmişteki (IsCurrent = false) belgeler de açılabilir: İK eski sözleşmeye bakabilsin.
        EmployeeDocument? document = await documentRepository.GetFirstAsync(d =>
            d.Id == request.DocumentId && d.UserId == request.UserId);

        if (document is null)
        {
            return BaseResult<DocumentLinkResult>.NotFound("Belge bulunamadı.");
        }

        // Özel nitelikli belge (sağlık raporu, adli sicil) her açıldığında kim açtı, ne zaman açtı yazılır.
        // ŞİMDİLİK uygulama kaydına; işlem kaydı modülü yapılınca oraya da yazılacak.
        if (DocumentTypeRules.IsSpecialCategory(document.Type))
        {
            logger.LogInformation("Özel nitelikli belge açıldı. Belge: {DocumentId}, Tür: {DocumentType}, Açan: {UserId}",
                document.Id, document.Type, currentUser.UserId);
        }

        string url = await documentStorage.GetDownloadUrlAsync(document.StorageKey, document.FileName, cancellationToken);
        DateTime expiresAt = DateTime.UtcNow.Add(FileLimits.DocumentLinkLifetime);

        return BaseResult<DocumentLinkResult>.Success(new DocumentLinkResult(url, expiresAt));
    }
}