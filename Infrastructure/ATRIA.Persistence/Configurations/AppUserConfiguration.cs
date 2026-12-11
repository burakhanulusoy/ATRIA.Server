using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

// Identity'nin kendi alanlarının (Email, UserName...) ayarlarını Identity zaten yapıyor; burada sadece bizim eklediklerimiz var.
public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("Users");   // "AspNetUsers" yerine

        builder.Property(u => u.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.LastName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Title).HasMaxLength(150).IsRequired();
        // DEĞİŞTİ: IsRequired kaldırıldı; taslakta kullanıcı adı henüz yok.
        builder.Property(u => u.LoginName).HasMaxLength(100);
        builder.Property(u => u.ProfilePhotoPath).HasMaxLength(500);
        builder.Property(u => u.Status).HasConversion<string>().HasMaxLength(30);

        // FullName hesaplanan bir alan, sütunu yok. EF zaten eşlemezdi; okuyan kişi anlasın diye açıkça yazıyoruz.
        builder.Ignore(u => u.FullName);

        // Kullanıcı adı ŞİRKET İÇİNDE benzersiz: ABC'de bir "ahmet.yilmaz", Nova'da başka bir "ahmet.yilmaz" olabilir.
        builder.HasIndex(u => new { u.CompanyId, u.LoginName }).IsUnique();

        // ŞİRKET İLİŞKİSİ. CompanyId nullable: uygulama sahibinin şirketi yok.
        // (Departman ilişkisini DepartmentConfiguration'da tanımladık; aynı ilişkiyi iki yerde yazmıyoruz.)
        builder.HasOne(u => u.Company)
               .WithMany(c => c.Users)
               .HasForeignKey(u => u.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}