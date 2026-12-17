namespace ATRIA.Domain.Entities;

// İşlem kaydındaki ek bilgi: "Gerekçe: Kıdem 5 yılı doldurdu", "Deneme: 31". Kaydın içinde JSON olarak durur.
public class AuditLogDetail
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}