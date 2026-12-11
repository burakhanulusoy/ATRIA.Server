using ATRIA.Domain.Enums;

namespace ATRIA.Application.Constants;

// Belge türlerinin ekrandaki adları (onaylı "Belgeler" tasarımındaki adlar).
// Backend bunları hata mesajlarında kullanır: "İşe giriş sağlık raporu yüklenmedi."
public static class DocumentTypeNames
{
    public static string Get(DocumentType type)
    {
        switch (type)
        {
            case DocumentType.IdentityCard: return "Kimlik fotokopisi";
            case DocumentType.EmploymentContract: return "İmzalı iş sözleşmesi";
            case DocumentType.Diploma: return "Diploma";
            case DocumentType.Residence: return "İkametgah";
            case DocumentType.HealthReport: return "İşe giriş sağlık raporu";
            case DocumentType.CriminalRecord: return "Adli sicil kaydı";
            case DocumentType.Cv: return "CV";
            case DocumentType.MilitaryStatus: return "Askerlik durum belgesi";
            case DocumentType.Certificate: return "Sertifika";
            case DocumentType.SgkEntryNotice: return "SGK işe giriş bildirgesi";
            default: return type.ToString();
        }
    }
}