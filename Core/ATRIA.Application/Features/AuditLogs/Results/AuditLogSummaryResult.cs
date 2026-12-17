using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.AuditLogs.Results;

// İşlem kaydı ekranının üst kısmı: kartlar, günlük grafik, kategori dağılımı, işlem yapanlar ve uyarı bandı.
// "İşlem" = başarılı girişler dışındaki bütün kayıtlar (grafikler ve listeler bunu sayar).
// Kartların alt satırlarını ("31'i tek IP adresinden") Angular bu sayılardan kurar.
public class AuditLogSummaryResult
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public DateOnly PreviousFrom { get; set; }          // Karşılaştırma: hemen önceki eşit uzunluktaki dönem
    public DateOnly PreviousTo { get; set; }

    // Kart: Toplam kayıt (başarılı girişler dahil); altında "X işlem ve Y başarılı giriş"
    public int TotalCount { get; set; }
    public int PreviousTotalCount { get; set; }
    public int ActionCount { get; set; }
    public int PreviousActionCount { get; set; }         // Kategori panelindeki "Önceki 30 günde işlem"
    public int LoginCount { get; set; }

    // Kart: Kritik olay
    public int CriticalCount { get; set; }
    public int PreviousCriticalCount { get; set; }

    // Kart: Başarısız giriş; altında "31'i tek IP adresinden" (en çok deneme gelen adresin sayısı)
    public int FailedLoginCount { get; set; }
    public int PreviousFailedLoginCount { get; set; }
    public int FailedLoginTopIpCount { get; set; }

    // Kart: Kilitlenen hesap (farklı hesap sayısı); altında hesapların adları (en fazla 5)
    public int LockedAccountCount { get; set; }
    public int PreviousLockedAccountCount { get; set; }
    public List<string> LockedAccountNames { get; set; } = [];

    public List<AuditLogDayResult> Days { get; set; } = [];                // Günlük işlemler grafiği (her gün, boş günler dahil)
    public List<AuditLogCategoryShareResult> Categories { get; set; } = []; // Kategoriye göre (büyükten küçüğe)
    public List<AuditLogActorCountResult> Actors { get; set; } = [];       // En çok işlem yapanlar; İşlemi yapan süzgecinin listesi
    public List<AuditLogAlertResult> Alerts { get; set; } = [];            // Uyarı bandı: son 24 saatteki Kritik olaylar (dönemden bağımsız)
}

// Grafikte bir gün: kategori başına sayı (altı kategori her zaman, sıfırlar dahil). Hafta sonu ve tatil IsWorkDay false (gri zemin).
public class AuditLogDayResult
{
    public DateOnly Date { get; set; }
    public bool IsWorkDay { get; set; }
    public int Total { get; set; }
    public List<AuditLogCategoryCountResult> Counts { get; set; } = [];
}

public class AuditLogCategoryCountResult
{
    public AuditCategory Category { get; set; }
    public int Count { get; set; }
}

// Kategori dağılımı: sayı ve yüzde ("%31")
public class AuditLogCategoryShareResult
{
    public AuditCategory Category { get; set; }
    public int Count { get; set; }
    public int Percent { get; set; }
}

// İşlemi yapan ve işlem sayısı. Oturum açmamış birinin bütün denemeleri tek satır (ActorKind Anonymous).
public class AuditLogActorCountResult
{
    public AuditActorKind ActorKind { get; set; }
    public Guid? ActorUserId { get; set; }
    public string ActorName { get; set; } = string.Empty;     // En yeni kayıttaki adı
    public string ActorDetail { get; set; } = string.Empty;   // Rolün Türkçe adı, "Sistem"; oturumsuzda boş
    public int Count { get; set; }
}

// Uyarı bandındaki Kritik olay. Banttaki cümleyi Angular özetten ve ek bilgilerden kurar.
public class AuditLogAlertResult
{
    public Guid Id { get; set; }                               // "Kayıtları göster": ayrıntıyı açar
    public string Number { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public string EventCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TargetName { get; set; } = string.Empty;
    public string? TargetDetail { get; set; }
    public string? Summary { get; set; }
    public string IpAddress { get; set; } = string.Empty;
    public string? IpAddressValue { get; set; }
    public List<AuditLogDetail> Details { get; set; } = [];
    public bool ConcernsMe { get; set; }                       // Hedef müdürün kendi hesabı: "Şifremi değiştir" düğmesi görünür
}