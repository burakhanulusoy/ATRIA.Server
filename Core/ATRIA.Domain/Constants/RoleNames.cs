namespace ATRIA.Domain.Constants;

// Sistemdeki 5 rolün adları. Kodun hiçbir yerinde rol adını elle "HumanResources" diye yazmıyoruz, hep buradan alıyoruz.
// Böylece yazım hatası derlemede yakalanır, bir rolün adı değişirse tek yerden değişir.
public static class RoleNames
{
    public const string AppOwner = "AppOwner";                   // Uygulama sahibi (biz): şirket kurar, şirketlerin içeriğini GÖREMEZ
    public const string Manager = "Manager";                     // Müdür (şirket admini): şirkette her şey
    public const string HumanResources = "HumanResources";       // İK: kişiler, özlük dosyaları, izinlerde ikinci onay
    public const string DepartmentManager = "DepartmentManager"; // Departman yöneticisi: izinde ilk onay, görevlerde "yapıldı" onayı
    public const string Employee = "Employee";                   // Çalışan

    // Seed (rolleri veritabanına ilk ekleme) adımında hepsini dönmek için
    public static readonly string[] All = [AppOwner, Manager, HumanResources, DepartmentManager, Employee];
}