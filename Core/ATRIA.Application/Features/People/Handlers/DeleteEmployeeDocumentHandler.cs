using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Handlers;

public class DeleteEmployeeDocumentHandler(
    IRepository<EmployeeDocument> documentRepository,
    IAuditLog auditLog, AuditPersonDescriber personDescriber,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteEmployeeDocumentCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DeleteEmployeeDocumentCommand request, CancellationToken cancellationToken)
    {
        // Şirket filtresi otomatik; UserId ile adres karışıklığı önlenir
        EmployeeDocument? document = await documentRepository.GetFirstAsync(d =>
                      d.Id == request.DocumentId && d.UserId == request.UserId && d.IsCurrent, d => d.User);

        if (document is null)
        {
            return BaseResult<bool>.NotFound("Belge bulunamadı.");
        }

        if (DocumentTypeRules.IsRequired(document.Type))
        {
            return BaseResult<bool>.Conflict("Zorunlu belgeler silinemez, sadece yenisiyle değiştirilebilir.");
        }

        // Soft delete (AuditInterceptor): satır IsDeleted = true olur, listeden düşer.
        // S3'teki dosya SİLİNMEZ: özlük belgelerinin yasal saklama süresi var. Kalıcı silme, ileride
        // saklama süresi dolanları temizleyecek arka plan işinin görevi.
        documentRepository.Delete(document);


        // İşlem kaydı: silmeyle aynı SaveChanges'te yazılır
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.DocumentDeleted,
            TargetType = AuditTargetType.Person,
            TargetId = document.User.Id,
            TargetName = document.User.FullName,
            TargetDetail = await personDescriber.DescribeAsync(document.User),
            Summary = DocumentTypeNames.Get(document.Type),
            Details =
            [
                new AuditLogDetail { Label = "Belge", Value = DocumentTypeNames.Get(document.Type) },
                new AuditLogDetail { Label = "Dosya", Value = document.FileName }
            ]
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}