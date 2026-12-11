using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Results;

public class EmployeeDocumentsResult
{
    public int RequiredCount { get; set; }                                  // 6
    public int UploadedRequiredCount { get; set; }                          // 4
    public IReadOnlyList<DocumentType> MissingRequiredTypes { get; set; } = [];  // Alttaki "2 zorunlu belge eksik: ..." yazısı
    public IReadOnlyList<EmployeeDocumentResult> Documents { get; set; } = [];
}