using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");

        builder.Property(d => d.Name).HasMaxLength(100).IsRequired();

        // Bir şirkette aynı katta iki departman olamaz.
        // HasFilter: silinmiş (soft delete) departmanlar bu kurala dahil değil; silinen Kat 2'nin yerine yeni bir Kat 2 açılabilsin.
        // PostgreSQL'de sütun adları büyük harf içerdiği için tırnak içinde yazılır: "IsDeleted"
        builder.HasIndex(d => new { d.CompanyId, d.Floor })
               .IsUnique()
               .HasFilter("\"IsDeleted\" = false");

        // ŞİRKET İLİŞKİSİ: her departman bir şirkete ait, bir şirketin çok departmanı var.
        builder.HasOne(d => d.Company)
               .WithMany(c => c.Departments)
               .HasForeignKey(d => d.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);

        // YÖNETİCİ İLİŞKİSİ: departmanın bir yöneticisi olabilir.
        // WithMany() boş: AppUser'da "yönettiğim departmanlar" listesi tutmuyoruz, bu yüzden karşı tarafta alan yok.
        builder.HasOne(d => d.Manager)
               .WithMany()
               .HasForeignKey(d => d.ManagerId)
               .OnDelete(DeleteBehavior.Restrict);

        // KİŞİLER İLİŞKİSİ: departmanın kişileri, kişinin departmanı.
        // Department ile AppUser arasında iki ilişki olduğu için ikisini de burada açıkça tanımlıyoruz;
        // yoksa EF Core "Manager" ile "Users" ilişkisini birbirine karıştırır ve migration hata verir.
        builder.HasMany(d => d.Users)
               .WithOne(u => u.Department)
               .HasForeignKey(u => u.DepartmentId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}