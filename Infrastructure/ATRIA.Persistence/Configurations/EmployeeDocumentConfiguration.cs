using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class EmployeeDocumentConfiguration : IEntityTypeConfiguration<EmployeeDocument>
{
    public void Configure(EntityTypeBuilder<EmployeeDocument> builder)
    {
        builder.ToTable("EmployeeDocuments");

        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(d => d.FileName).HasMaxLength(255).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(d => d.StorageKey).HasMaxLength(500).IsRequired();

        // En sık sorgu: "Bu kişinin GÜNCEL belgeleri". Bu üç sütunla index olunca hızlı.
        builder.HasIndex(d => new { d.UserId, d.Type, d.IsCurrent });

        // Belgenin sahibi. AppUser'daki Documents listesine bağlanıyor.
        builder.HasOne(d => d.User)
               .WithMany(u => u.Documents)
               .HasForeignKey(d => d.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        // Yükleyen kişi. İKİNCİ bir AppUser ilişkisi olduğu için açıkça tanımlıyoruz
        // (Department'taki Manager/Users durumu gibi; yoksa EF ikisini karıştırır).
        builder.HasOne(d => d.UploadedBy)
               .WithMany()
               .HasForeignKey(d => d.UploadedById)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Company)
               .WithMany()
               .HasForeignKey(d => d.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}