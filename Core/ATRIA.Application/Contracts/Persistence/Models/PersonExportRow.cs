using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Excel'e giden satır. Bilerek YOK: T.C. kimlik no, doğum tarihi, adres, acil durum kişisi (KVKK: veri en aza indirme).
public record PersonExportRow(
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    string Title,
    string? DepartmentName,
    string? Role,
    AccountStatus Status,
    DateOnly? StartDate,
    WorkType? WorkType,
    ContractType? ContractType,
    DateOnly? ContractEndDate,
    int? AnnualLeaveDays,
    int UploadedRequiredDocumentCount,
    DateOnly? HealthReportExpiresOn,
    DateTime? LastLoginAt);