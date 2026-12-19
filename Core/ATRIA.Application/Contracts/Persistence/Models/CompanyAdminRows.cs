using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Şirketler listesinin bir satırı (veritabanından ham hali; durum rozeti Application'da hesaplanır)
public record CompanyAdminRow(
    Guid Id,
    string Name,
    string Code,
    string Sector,
    CompanyStatus Status,
    SubscriptionPlan Plan,
    DateOnly SubscriptionEndDate,
    int UserLimit,
    DateTime CreatedAt,
    int SeatCount,            // Aktif + ilk girişi bekleyen (taslak ve kapalı hesaplar sayılmaz)
    string? ManagerName);     // İlk müdürün adı; müdür yoksa null

// Şirket ayrıntısındaki müdür bilgisi
public record CompanyManagerRow(
    Guid Id,
    string FullName,
    string? LoginName,
    string Email,
    AccountStatus Status,
    DateTime? LastLoginAt);