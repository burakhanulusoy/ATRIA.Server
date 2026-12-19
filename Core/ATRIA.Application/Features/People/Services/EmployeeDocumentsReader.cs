using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.People.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;

namespace ATRIA.Application.Features.People.Services;

// Bir kişinin özlük dosyası: güncel belgeler ve zorunlu belge özeti.
// İK'nın kişi sayfası (GetEmployeeDocumentsHandler) ve kişinin kendi Profilim'i (P9) aynı listeyi gösterir.
// Kişinin bu şirkette olup olmadığına çağıran bakar.
public class EmployeeDocumentsReader(
    IRepository<EmployeeDocument> documentRepository,
    IMapper mapper)
{
    public async Task<EmployeeDocumentsResult> ReadAsync(Guid userId)
    {
        // Sadece GÜNCEL belgeler; yükleyen kişi de yüklenir (Eager loading: "Gül Kara yükledi")
        var documents = await documentRepository.GetWhereAsync(
            d => d.UserId == userId && d.IsCurrent,
            d => d.UploadedBy);

        // Ekrandaki sıra: türe göre (enum sırası tasarımdaki sırayla aynı), aynı türde eskiden yeniye
        List<EmployeeDocumentResult> items = mapper.Map<List<EmployeeDocumentResult>>(
            documents.OrderBy(d => d.Type).ThenBy(d => d.CreatedAt).ToList());

        // Zorunlu belge özeti
        List<DocumentType> missing = DocumentTypeRules.RequiredTypes
            .Where(type => !items.Any(d => d.Type == type))
            .ToList();

        return new EmployeeDocumentsResult
        {
            RequiredCount = DocumentTypeRules.RequiredTypes.Count(),
            UploadedRequiredCount = DocumentTypeRules.RequiredTypes.Count() - missing.Count,
            MissingRequiredTypes = missing,
            Documents = items
        };
    }
}