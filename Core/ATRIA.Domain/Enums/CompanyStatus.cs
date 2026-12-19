namespace ATRIA.Domain.Enums;

/// <summary>Şirketin durumu. Uygulama sahibinin "Şirketler" ekranındaki Durum sütunu.</summary>
public enum CompanyStatus
{
    /// <summary>Kurulumda: şirket açıldı ama müdür henüz ilk girişini tamamlamadı (şifresini belirlemedi).</summary>
    Setup = 1,

    /// <summary>Aktif: şirket uygulamayı kullanıyor.</summary>
    Active = 2,

    /// <summary>Askıya alındı: uygulama sahibi durdurdu, kimse giriş yapamaz.</summary>
    Suspended = 3
}