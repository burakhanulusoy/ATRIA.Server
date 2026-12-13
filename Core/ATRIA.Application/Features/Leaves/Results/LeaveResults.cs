using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Results;

// Bir izin talebinin ekrandaki hali (çalışanın kendi listesi ve talep kartı)
public class LeaveRequestResult
{
    public Guid Id { get; set; }
    public LeaveType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public HalfDayPart? HalfDay { get; set; }
    public decimal Days { get; set; }              // Talep anında hesaplanan iş günü
    public string? Reason { get; set; }
    public LeaveStatus Status { get; set; }
    public bool HasDocument { get; set; }          // Belgenin kendisi değil, sadece var mı
    public DateTime CreatedAt { get; set; }
}

// Kişinin bir yıldaki izin durumu. "İzinlerim" ekranındaki hak çubuğu bundan çizilir.
public class LeaveBalanceResult
{
    public int Year { get; set; }

    // ---------- YILLIK İZİN ----------
    public decimal Entitlement { get; set; }       // Hak (kişiye özel ya da şirketin varsayılanı)
    public decimal CarriedOver { get; set; }       // (YENİ) Geçen yıldan devir ("2026'dan devir: 2 gün")
    public decimal CarriedOverRemaining { get; set; } // (YENİ) Devirden kalan (kullanılan gün önce devirden düşer)
    public decimal Adjustments { get; set; }       // İK düzeltmelerinin toplamı (açılış bakiyesi, ek izin, hata düzeltmesi)
    public decimal Used { get; set; }              // Onaylanmış
    public decimal Pending { get; set; }           // Onay bekleyen
    public decimal Remaining { get; set; }         // Hak + devir + düzeltme − kullanılan
    public decimal Available { get; set; }         // Kalan − bekleyen: yeni talep en fazla bu kadar

    // ---------- MAZERET İZNİ ----------
    public int ExcuseLimit { get; set; }           // Şirketin yıllık mazeret sınırı
    public decimal ExcuseUsed { get; set; }
    public decimal ExcusePending { get; set; }
    public decimal ExcuseAvailable { get; set; }
}

// Belgeyi açma bağlantısı (5 dakika geçerli)
public record LeaveDocumentLinkResult(string Url, string FileName);