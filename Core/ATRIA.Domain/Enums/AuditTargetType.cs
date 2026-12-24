namespace ATRIA.Domain.Enums;

// İşlemin neye yapıldığı (ekrandaki "Hedef" sütunu ve "Bu kişiyle ilgili kayıtlar" süzgeci).
public enum AuditTargetType
{
    Person = 1,        // Bir kişi (hesabı, iş bilgileri, giriş denemesi yapılan hesap)
    Department = 2,
    Company = 3,       // Şirket ayarları
    LeaveRequest = 4,
    Holiday = 5,
    Document = 6,      // Özlük belgesi ya da izin belgesi
    Report = 7,        // Rapor, izin defteri, toplantı kayıtları dosyası
    IpAddress = 8,     // Bir IP adresi (aynı adresten yoğun giriş denemesi)
    ApiEndpoint = 9,   // Bir API adresi (yetkisiz işlem, geçersiz token, istek sınırı): "GET /api/audit-logs"
    SupportTicket = 10, // Destek talebi: "D-2026-000148"
    AiSettings = 11,   // Yapay zekâ anahtarı ya da bir işin modeli
    Meeting = 12       // Toplantının özeti
}