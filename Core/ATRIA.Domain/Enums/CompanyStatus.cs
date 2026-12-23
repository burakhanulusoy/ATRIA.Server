namespace ATRIA.Domain.Enums;

// Şirketin durumu. Uygulama sahibinin "Şirketler" ekranındaki Durum sütunu.
public enum CompanyStatus
{
    // Kurulumda: şirket açıldı ama müdür henüz ilk girişini tamamlamadı (şifresini belirlemedi).
    Setup = 1,

    // Aktif: şirket uygulamayı kullanıyor.
    Active = 2,

    // Askıya alındı: uygulama sahibi durdurdu, kimse giriş yapamaz.
    Suspended = 3
}