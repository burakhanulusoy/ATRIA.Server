using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Models;

// Handler'ın işlem kaydına verdiği bilgi: SADECE olay, hedef, özet ve değişiklikler.
// İşlemi yapan, rolü, şirket, IP, cihaz ve zaman AuditLogWriter tarafından otomatik doldurulur; handler unutamaz.
public class AuditEntry
{
    public required AuditEventDefinition Event { get; init; }      // AuditEvents.ReportSettingsChanged gibi

    public required AuditTargetType TargetType { get; init; }
    public Guid? TargetId { get; init; }
    public required string TargetName { get; init; }               // "Can Öztürk", "Rapor ayarları"
    public string? TargetDetail { get; init; }                     // "Yazılım", "ABC Yazılım A.Ş."

    public string? Summary { get; init; }                          // Tablodaki ikinci satır; çoğu zaman AuditChangeList.BuildSummary()
    public IReadOnlyList<AuditLogChange> Changes { get; init; } = [];
    public IReadOnlyList<AuditLogDetail> Details { get; init; } = [];

    // İsteğe bağlı ayarlar (çoğu kayıtta boş kalır):
    public AuditSeverity? Severity { get; init; }      // Katalogdaki önemi YÜKSELTMEK için (müdür hesabı kilitlendi: Kritik)
    public Guid? CompanyId { get; init; }              // Token'sız istekte şirket biliniyorsa (başarısız giriş, 2. adım)
    public AuditActorKind? ActorKind { get; init; }    // Boşsa: giriş yapılmışsa Kişi, yapılmamışsa Sistem
    public Guid? ActorUserId { get; init; }            // Token henüz yokken işlemi yapan kişi (başarılı giriş); ad ve rol veritabanından
    public bool PlatformActor { get; init; }           // Uygulama sahibi yaptı (şirketi kurmak): ActorKind Sistem ile; şirketin kaydında
                                                       // "Atria" görünür, uygulama sahibinin IP'si ve cihazı yazılmaz
}