using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Queries;

// İşlem kaydı listesi ile Excel'in (4c) ORTAK süzgeci: aynı doğrulama ve aynı sorgu
public interface IAuditLogFilter
{
    DateOnly? From { get; }               // Boşsa: bitişten 30 gün geriye
    DateOnly? To { get; }                 // Boşsa: bugün (Türkiye)
    AuditCategory? Category { get; }
    AuditSeverity? Severity { get; }
    Guid? ActorUserId { get; }            // "Bu kullanıcının yaptığı işlemler" ve İşlemi yapan süzgeci
    AuditActorKind? ActorKind { get; }    // System: "Atria (otomatik)", Anonymous: "Oturum açılmadı"
    Guid? TargetId { get; }               // "Bu kişiyle ilgili kayıtlar"
    string? Ip { get; }                   // "Bu IP adresinin bütün kayıtları"
    string? Search { get; }
    bool? IncludeLogins { get; }          // Boşsa false: başarılı girişler gizli
}