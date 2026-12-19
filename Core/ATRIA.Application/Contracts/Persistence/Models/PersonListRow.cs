using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Veritabanından gelen HAM satır. Fotoğraf YOLU taşır; imzalı adrese handler'da (AutoMapper) çevrilir.
// Persistence, Azure'u tanımamalı; bu yüzden adres üretimi burada yapılmaz.
public record PersonListRow(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    string Title,
    string? ProfilePhotoPath,
    Guid? DepartmentId,
    string? DepartmentName,
    string? Role,
    AccountStatus Status,
    DateTime? LastLoginAt,
    int UploadedRequiredDocumentCount,
    DateOnly? HealthReportExpiresOn,
    DateTime? SecuredAt);                    // Hesabı güvenliğe alındıysa (P8): Hesap sütununda "Güvenliğe alındı"