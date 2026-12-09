using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Entities.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace ATRIA.Persistence.Context;

// DEĞİŞTİ: constructor'a ICurrentUserService geldi. Şirket filtresi "giriş yapan hangi şirkette?" bilgisini buradan alır.
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService currentUser)
    : IdentityDbContext<AppUser, AppRole, Guid>(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Department> Departments => Set<Department>();

    // YENİ: Şirket filtresinin kullandığı değer: giriş yapanın şirketi.
    // ÖNEMLİ: Bu bir PROPERTY ve DbContext'in üzerinde duruyor. EF Core filtreyi bir kere kurar (OnModelCreating
    // uygulama boyunca bir kez çalışır) ama filtrede DbContext'in bir property'si geçtiği için bu değeri
    // HER SORGUDA yeniden okur. Böylece Ahmet'in isteğinde ABC'nin, Oğuz'un isteğinde Nova'nın Id'si kullanılır.
    private Guid? CurrentCompanyId => currentUser.CompanyId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // 1) Identity tabloları
        base.OnModelCreating(builder);

        // 2) Configurations klasöründeki bütün ayarlar
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // 3) Identity'nin yardımcı tablolarına sade isimler
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");

        // 4) DEĞİŞTİ: Global filtreler (soft delete + şirket) tek bir metotta
        ApplyGlobalFilters(builder);
    }

    // YENİ: Modeldeki her tabloya bakar ve uygun filtreleri ekler.
    //   BaseEntity'den türeyen     → soft delete filtresi   (Company, Department, ...)
    //   CompanyEntity'den türeyen  → şirket filtresi de     (Department, ...; ileride mesaj, izin, görev...)
    // Department ikisinden de türediği için İKİ filtreyi birden alır; isimli filtre olduğu için birbirini silmezler.
    private void ApplyGlobalFilters(ModelBuilder builder)
    {
        // ToList(): döngüde modele filtre ekliyoruz; listenin kopyası üzerinde dönmek daha güvenli.
        var entityTypes = builder.Model.GetEntityTypes().Select(t => t.ClrType).ToList();

        foreach (var type in entityTypes)
        {
            if (typeof(BaseEntity).IsAssignableFrom(type))
                InvokeGenericFilter(nameof(ApplySoftDeleteFilter), type, builder);

            if (typeof(CompanyEntity).IsAssignableFrom(type))
                InvokeGenericFilter(nameof(ApplyCompanyFilter), type, builder);
        }
    }

    // YENİ: Önceki adımda döngünün içinde yazdığımız "metodu bul → tipi ver → çağır" işlemini tek yere topladık.
    // Artık iki filtre metodu da aynı yardımcıyı kullanıyor; tekrar yok.
    // BindingFlags.Instance: metotlar artık static değil (şirket filtresi "this"e, yani bu context'e ihtiyaç duyuyor).
    // Invoke(this, ...): metodu BU context nesnesi üzerinden çağır.
    private void InvokeGenericFilter(string methodName, Type entityType, ModelBuilder builder)
        => typeof(AppDbContext)
            .GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType)
            .Invoke(this, [builder]);

    // Silinmişleri gizler: WHERE "IsDeleted" = false
    // (DEĞİŞTİ: static değil artık; iki filtre metodu aynı şekilde çağrılsın diye.)
    private void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder) where TEntity : BaseEntity
        => builder.Entity<TEntity>().HasQueryFilter(QueryFilterNames.SoftDelete, e => !e.IsDeleted);

    // YENİ: Sadece giriş yapanın şirketini gösterir: WHERE "CompanyId" = @CurrentCompanyId
    // CurrentCompanyId null ise (uygulama sahibi, giriş yapılmamış istek, arka plan işi) eşitlik hiçbir kayıtta
    // sağlanmaz ve HİÇBİR ŞEY dönmez. Bilerek böyle: şüphede kalırsan gösterme (güvenli varsayılan).
    private void ApplyCompanyFilter<TEntity>(ModelBuilder builder) where TEntity : CompanyEntity
        => builder.Entity<TEntity>().HasQueryFilter(QueryFilterNames.Company, e => e.CompanyId == CurrentCompanyId);
}