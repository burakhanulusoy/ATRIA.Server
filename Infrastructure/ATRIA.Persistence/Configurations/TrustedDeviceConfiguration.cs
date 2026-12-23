using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class TrustedDeviceConfiguration : IEntityTypeConfiguration<TrustedDevice>
{
    public void Configure(EntityTypeBuilder<TrustedDevice> builder)
    {
        builder.ToTable("TrustedDevices");

        // SHA-256 hex olarak 64 karakter; iki cihazın anahtarı aynı olamaz
        builder.Property(d => d.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(d => d.TokenHash).IsUnique();

        builder.Property(d => d.DeviceName).HasMaxLength(100).IsRequired();

        // Kişinin cihaz listesi
        builder.HasIndex(d => d.UserId);

        // Kullanıcılar silinmediği (kapatıldığı) için Restrict.
        builder.HasOne(d => d.User)
               .WithMany()
               .HasForeignKey(d => d.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}