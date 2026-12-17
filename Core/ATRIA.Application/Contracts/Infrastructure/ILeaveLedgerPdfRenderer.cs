namespace ATRIA.Application.Contracts.Infrastructure;

// Yıllık izin defterini PDF'e çevirir (QuestPDF, Infrastructure'da): kişi başına bir "izin kayıt belgesi",
// toplu belgede her kişi yeni sayfadan. Kararlar: proje notları, "İzin defteri kararları (16 Aralık 2026)".
public interface ILeaveLedgerPdfRenderer
{
    byte[] Render(LeaveLedgerDocument document);
}

// PDF ve Excel'e girecek her şey, ekrana hazır hâlde. GeneratedAt Türkiye saati. ScopeName: kişi adı, departman adı ya da
// "Tüm şirket". CompanyLogo: PNG/JPG; yoksa null.
public record LeaveLedgerDocument(
    string CompanyName,
    byte[]? CompanyLogo,
    DateTime GeneratedAt,
    string PreparedBy,
    int Year,
    string ScopeName,
    IReadOnlyList<LeaveLedgerPerson> People);

// Bir kişinin yılı. Bakiye LeaveBalanceService'ten (İzinlerim ve İK ekranıyla aynı hesap). Sadece yıllık izin.
public record LeaveLedgerPerson(
    string FullName,
    string Title,
    string? DepartmentName,
    string? MaskedNationalId,          // "*******8901"; girilmemişse boş
    DateOnly? EmploymentStartDate,     // İşe giriş
    string? ServiceLength,             // Hizmet süresi, belge tarihine göre: "3 yıl 2 ay"
    bool IsClosed,                     // Ayrıldı
    decimal Entitlement,               // Yılın hakkı
    decimal CarriedOver,               // Geçen yıldan devir
    decimal Adjustments,               // İK düzeltmelerinin toplamı
    decimal Used,                      // Kullanılan (onaylı)
    decimal Pending,                   // Onay bekleyen (deftere girmez, bilgi)
    decimal Remaining,                 // Kalan
    IReadOnlyList<LeaveLedgerAdjustment> AdjustmentRows,
    IReadOnlyList<LeaveLedgerEntry> Entries);

public record LeaveLedgerAdjustment(DateOnly Date, decimal Days, string Reason, string AdjustedBy);

// Bir yıllık izin. ReturnDate: işe dönüş (bitişten sonraki ilk iş günü; sabah yarım günde aynı gün, ReturnsAtNoon).
// HalfDayName: "sabah" ya da "öğleden sonra". ApprovedAt Türkiye saati.
public record LeaveLedgerEntry(
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly ReturnDate,
    bool ReturnsAtNoon,
    decimal Days,
    string? HalfDayName,
    DateTime? ApprovedAt,
    string? ApprovedBy);