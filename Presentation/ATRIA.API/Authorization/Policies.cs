namespace ATRIA.API.Authorization;

// Yetki kurallarının (policy) adları. Endpoint'lerde elle "ManagerOrHumanResources" yazmıyoruz, buradan alıyoruz.
// Rol adı yerine "ne yapabilir" diye düşünülen kurallar: ileride bir kurala yeni bir rol eklemek gerekirse
// sadece kuralın tanımını değiştiririz, endpoint'lere dokunmayız.
public static class Policies
{
    // Bir şirketin herhangi bir kullanıcısı (token'ında şirket Id'si olan herkes).
    // Ofis, mesajlar, izinlerim, görevlerim gibi herkesin kullandığı ekranlar için.
    public const string CompanyUser = "CompanyUser";

    // Şirket yönetimi: müdür ve İK. (Kişiler, departmanlar, şirket ayarları...)
    public const string ManagerOrHumanResources = "ManagerOrHumanResources";

    // Uygulama sahibi (şirket kurma, abonelikler).
    public const string AppOwner = "AppOwner";


    // YENİ: Sadece ilk giriş endpoint'leri (KVKK onayı, şifre belirleme) için.
    // Giriş yapmış olmak yeterli; "setupRequired" işaretli token da kabul edilir.
    public const string FirstLoginSetup = "FirstLoginSetup";

}