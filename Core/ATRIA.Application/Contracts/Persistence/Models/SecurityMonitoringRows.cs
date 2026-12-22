using System.Net;

namespace ATRIA.Application.Contracts.Persistence.Models;

// Güvenlik sayfasının sorgu satırları (Yönetim paneli Y2). Kişi adı ve kullanıcı adı bilerek hiçbirinde yok.

// Bir olayın bir şirkette bir saatteki sayısı. Hour: o saatin başlangıcı (UTC). CompanyId boşsa şirketi belli değil.
public record SecurityHourlyRow(string EventCode, Guid? CompanyId, DateTime Hour, int Count);

// En çok sorun çıkaran adresler
public record SecurityIpRow(
    IPAddress IpAddress,
    int TotalCount,
    int FailedLoginCount,
    int AccountLockedCount,
    int RateLimitedCount,
    int BotCheckFailedCount,
    DateTime LastEventAt);

// Bir adresin olay, hesap ve şirket kırılımı. TargetId sadece "kaç farklı hesap" saymak için, cevaba yazılmaz.
public record SecurityIpActivityRow(string EventCode, Guid? TargetId, Guid? CompanyId, int Count, DateTime FirstAt, DateTime LastAt);

// "Dikkat" kartlarının kaynağı: bir kritik kayıt
public record SecurityCriticalRow(string EventCode, Guid? CompanyId, IPAddress? IpAddress, DateTime OccurredAt);