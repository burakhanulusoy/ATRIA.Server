using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.Property(n => n.Kind).HasConversion<string>().HasMaxLength(40);
        builder.Property(n => n.Title).HasMaxLength(200).IsRequired();
        builder.Property(n => n.Text).HasMaxLength(500).IsRequired();

        builder.HasIndex(n => new { n.UserId, n.SentAt });   // Kişinin paneli
        builder.HasIndex(n => n.SentAt);                     // 90 gün temizliği

        // Birleşen bildirim kişi başına tek satır: aynı anda gelen iki talep iki satır açamasın
        builder.HasIndex(n => new { n.UserId, n.Kind })
            .IsUnique()
            .HasFilter("\"ItemCount\" IS NOT NULL");

        builder.HasOne<AppUser>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(n => n.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}