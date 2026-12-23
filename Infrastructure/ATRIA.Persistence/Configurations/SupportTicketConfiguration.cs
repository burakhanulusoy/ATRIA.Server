using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

// Destek talebi. Şirket filtresi AppDbContext'te (CompanyId boş olabildiği için elle veriliyor).
public class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> builder)
    {
        builder.Property(t => t.Number).UseIdentityAlwaysColumn();
        builder.HasIndex(t => t.Number).IsUnique();

        builder.Property(t => t.Topic).HasConversion<string>().HasMaxLength(30);
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(30);

        builder.Property(t => t.OpenedByName).HasMaxLength(200).IsRequired();
        builder.Property(t => t.OpenedByRole).HasMaxLength(40);
        builder.Property(t => t.Title).HasMaxLength(120).IsRequired();
        builder.Property(t => t.Device).HasMaxLength(64);


        // Giriş yapamayanın formu (D2)
        builder.Property(t => t.ContactEmail).HasMaxLength(256);
        builder.Property(t => t.ContactCompanyCode).HasMaxLength(20);
        builder.HasIndex(t => new { t.ContactEmail, t.CreatedAt });     // Adres başına günlük sınır

        // ÇAKIŞMA KORUMASI (xmin): müşteri ve Atria aynı anda yazarsa ikincisi 409 alır, durum yanlış kalmaz
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(t => new { t.CompanyId, t.LastActivityAt });   // Şirketin listesi
        builder.HasIndex(t => new { t.Status, t.WaitingSince });        // Uygulama sahibinin cevap bekleyenleri

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(t => t.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(t => t.OpenedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}