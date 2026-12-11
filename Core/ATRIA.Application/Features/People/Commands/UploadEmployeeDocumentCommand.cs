using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Belge yükle ya da değiştir. Aynı türde güncel belge varsa (sertifika hariç) yenisi onun yerine geçer.
// Dönüş: yeni belgenin Id'si.
public record UploadEmployeeDocumentCommand(
    Guid UserId,
    DocumentType Type,
    DateOnly? ExpiresOn,          // Sadece sağlık raporunda
    Stream Content,
    string FileName,              // Kullanıcının dosya adı: "is_sozlesmesi_imzali.pdf"
    string ContentType,
    long SizeInBytes) : IRequest<BaseResult<Guid>>;



