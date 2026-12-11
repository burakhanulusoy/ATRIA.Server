using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Constants;

// Belge türlerinin kuralları. Bir kural değişirse (örn. yeni zorunlu belge) sadece burası değişir.
public static class DocumentTypeRules
{
    // Hesap açılması için yüklenmesi ZORUNLU 6 belge.
    public static readonly DocumentType[] RequiredTypes =
    [
        DocumentType.IdentityCard,
        DocumentType.EmploymentContract,
        DocumentType.Diploma,
        DocumentType.Residence,
        DocumentType.HealthReport,
        DocumentType.CriminalRecord
    ];

    public static bool IsRequired(DocumentType type)
    {
        return RequiredTypes.Contains(type);
    }

    // KVKK'da özel nitelikli veri: her açılış ve indirme işlem kaydına yazılacak.
    public static bool IsSpecialCategory(DocumentType type)
    {
        return type == DocumentType.HealthReport || type == DocumentType.CriminalRecord;
    }

    // Geçerlilik bitişi girilmesi gereken belgeler (tasarımda sağlık raporunda "Geçerlilik bitişi" var).
    public static bool HasExpiryDate(DocumentType type)
    {
        return type == DocumentType.HealthReport;
    }

    // Aynı türden birden fazla GÜNCEL belge olabilir mi? (Sertifikalar evet; diğerlerinde yeni yüklenen eskisinin yerini alır.)
    public static bool AllowsMultiple(DocumentType type)
    {
        return type == DocumentType.Certificate;
    }
}