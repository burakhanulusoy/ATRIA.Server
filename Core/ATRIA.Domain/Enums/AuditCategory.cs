namespace ATRIA.Domain.Enums;

// İşlem kaydının kategorisi. Ekrandaki "Kategori" süzgeci, grafik renkleri ve Excel bu değere bakar.
public enum AuditCategory
{
    People = 1,           // Kişiler: hesap açma, iş ve kişisel bilgiler, özlük belgeleri, hesap kapatma
    Leaves = 2,           // İzinler: onay, red, iptal, kısaltma, bakiye düzeltmesi, tatiller
    Viewing = 3,          // Görüntüleme ve indirme: özlük belgesi açma, rapor ve izin defteri indirme
    Security = 4,         // Güvenlik: girişler, kilitlenme, yetkisiz işlem, istek sınırı
    CompanySettings = 5,  // Şirket ayarları: şirket bilgileri, izin ve rapor ayarları, logo
    Departments = 6       // Departmanlar: oluşturma, düzenleme, silme, yönetici değiştirme
}