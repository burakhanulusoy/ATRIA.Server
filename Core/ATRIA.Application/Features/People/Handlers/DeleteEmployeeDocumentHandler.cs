using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.People.Handlers;

public class DeleteEmployeeDocumentHandler(
    IRepository<EmployeeDocument> documentRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteEmployeeDocumentCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(DeleteEmployeeDocumentCommand request, CancellationToken cancellationToken)
    {
        // Şirket filtresi otomatik; UserId ile adres karışıklığı önlenir
        EmployeeDocument? document = await documentRepository.GetFirstAsync(d =>
            d.Id == request.DocumentId && d.UserId == request.UserId && d.IsCurrent);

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
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return BaseResult<bool>.Success(true);
    }
}