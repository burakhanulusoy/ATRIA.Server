using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Sihirbazın 2. sayfası: İş bilgileri. Departman, ünvan ve rol zorunlu; diğerleri taslakta boş kalabilir.
public record UpdateWorkInfoCommand(
    Guid Id,
    Guid DepartmentId,
    string Title,                     // "Mobil Geliştirici": kartında ve profilinde bu yazar
    string Role,                      // RoleNames.Employee / DepartmentManager / HumanResources
    DateOnly? StartDate,              // İşe başlama
    WorkType? WorkType,               // Tam zamanlı / yarı zamanlı
    ContractType? ContractType,       // Belirsiz süreli / belirli süreli
    DateOnly? ContractEndDate,        // Sadece belirli süreli sözleşmede
       int AnnualLeaveDays,
    // (YENİ) Hesabı açılmış kişinin yıllık hakkı DEĞİŞİYORSA zorunlu gerekçe ve geçerli olacağı yıl (boşsa bu yıl).
    // Taslakta (hesap açılmadan) hak serbestçe girilir; bu alanlar gerekmez.
    string? AnnualLeaveChangeReason = null,
    int? AnnualLeaveEffectiveYear = null) : IRequest<BaseResult<bool>>;