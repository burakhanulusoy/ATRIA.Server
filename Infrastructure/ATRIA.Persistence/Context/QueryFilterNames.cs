namespace ATRIA.Persistence.Context;

// Global sorgu filtrelerinin adları.
// EF Core 10+ "isimli filtre" destekliyor: bir tabloda birden fazla filtre olabiliyor (soft delete + şirket)
// ve gerektiğinde sadece birini kapatabiliyoruz: IgnoreQueryFilters([QueryFilterNames.SoftDelete])
public static class QueryFilterNames
{
    public const string SoftDelete = "SoftDelete";   // Silinmiş kayıtları gizler
    public const string Company = "Company";         // Sadece giriş yapanın şirketini gösterir (sonraki adımlarda)
}