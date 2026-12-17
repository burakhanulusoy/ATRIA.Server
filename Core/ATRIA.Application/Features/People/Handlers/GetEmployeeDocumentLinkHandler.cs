using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Queries;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Handlers;

public class GetEmployeeDocumentLinkHandler(
    IRepository<EmployeeDocument> documentRepository,
    IDocumentStorage documentStorage,
    ICurrentUserService currentUser,
    IAuditLog auditLog,
    AuditPersonDescriber personDescriber) : IRequestHandler<GetEmployeeDocumentLinkQuery, BaseResult<DocumentLinkResult>>
{
    public async Task<BaseResult<DocumentLinkResult>> Handle(GetEmployeeDocumentLinkQuery request, CancellationToken cancellationToken)
    {
        // Şirket filtresi otomatik (EmployeeDocument bir CompanyEntity): başka şirketin belgesi bulunamaz.
        // UserId de kontrol ediliyor: adres /people/{ahmet}/documents/{ayşenin-belgesi} şeklinde karıştırılamasın.
        // Geçmişteki (IsCurrent = false) belgeler de açılabilir: İK eski sözleşmeye bakabilsin.
        EmployeeDocument? document = await documentRepository.GetFirstAsync(d =>
            d.Id == request.DocumentId && d.UserId == request.UserId, d => d.User);

        if (document is null)
        {
            return BaseResult<DocumentLinkResult>.NotFound("Belge bulunamadı.");
        }

        string url = await documentStorage.GetDownloadUrlAsync(document.StorageKey, document.FileName, cancellationToken);
        DateTime expiresAt = DateTime.UtcNow.Add(FileLimits.DocumentLinkLifetime);

        // İşlem kaydı (her açılış ayrı kayıt; kişinin kendi belgesi hariç). Kayıt yazılamazsa bağlantı verilmez.
        if (document.UserId != currentUser.UserId)
        {
            await auditLog.AddAndSaveAsync(await BuildAuditEntryAsync(document), cancellationToken);
        }

        return BaseResult<DocumentLinkResult>.Success(new DocumentLinkResult(url, expiresAt));
    }

    // Belge türü, dosya adı; geçmişteki bir belgeyse o da yazılır
    private async Task<AuditEntry> BuildAuditEntryAsync(EmployeeDocument document)
    {
        var details = new List<AuditLogDetail>
        {
            new() { Label = "Belge", Value = DocumentTypeNames.Get(document.Type) },
            new() { Label = "Dosya", Value = document.FileName }
        };

        if (!document.IsCurrent)
        {
            details.Add(new AuditLogDetail { Label = "Belge durumu", Value = "Geçmiş belge" });
        }

        return new AuditEntry
        {
            Event = AuditEvents.EmployeeDocumentViewed,
            TargetType = AuditTargetType.Person,
            TargetId = document.User.Id,
            TargetName = document.User.FullName,
            TargetDetail = await personDescriber.DescribeAsync(document.User),
            Summary = DocumentTypeNames.Get(document.Type),
            Details = details
        };
    }
}