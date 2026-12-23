using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class BackupCodeConfiguration : IEntityTypeConfiguration<BackupCode>
{
    public void Configure(EntityTypeBuilder<BackupCode> builder)
    {
        builder.ToTable("BackupCodes");

        // HMAC-SHA256 hex olarak 64 karakter
        builder.Property(c => c.CodeHash).HasMaxLength(64).IsRequired();

        // Kişinin geçerli kodları
        builder.HasIndex(c => c.UserId);

        // Kullanıcılar silinmediği (kapatıldığı) için Restrict.
        builder.HasOne(c => c.User)
               .WithMany()
               .HasForeignKey(c => c.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}