using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Application.Contracts.Persistence.Models;

// İşlem kaydı listesinin (ve 4c'de Excel'in) sorgu süzgeci. Tarihler UTC'ye çevrilmiş, arama çözülmüş hâliyle
// (AuditLogFilterBuilder kurar). Şirket filtresi sorguda otomatik (AppDbContext).
public record AuditLogQueryFilter(
    DateTime FromUtc,
    DateTime ToUtc,                      // Hariç: bitiş gününün ertesi 00:00 (Türkiye)
    AuditCategory? Category,
    AuditSeverity? Severity,
    Guid? ActorUserId,
    AuditActorKind? ActorKind,
    Guid? TargetId,
    IPAddress? IpAddress,
    string? Search,                      // Metin araması (kırpılmış); boşsa arama yok
    List<string> SearchEventCodes,       // Başlığı aramaya uyan olayların kodları (başlık veritabanında yok)
    long? SearchNumber,                  // Arama bir kayıt numarasıysa ("K-2026-018452" ya da "18452")
    bool IncludeLogins);                 // false: başarılı girişler listeye girmez

// Listenin bir satırı: değişiklikler ve ek bilgiler (JSON) okunmaz, onlar ayrıntıda
public record AuditLogListRow(
    Guid Id,
    long Number,
    DateTime OccurredAt,
    string EventCode,
    AuditCategory Category,
    AuditSeverity Severity,
    AuditActorKind ActorKind,
    Guid? ActorUserId,
    string ActorName,
    string? ActorRole,
    AuditTargetType TargetType,
    Guid? TargetId,
    string TargetName,
    string? TargetDetail,
    string? Summary,
    IPAddress? IpAddress);