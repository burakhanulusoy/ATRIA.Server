using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MeetingConfiguration : IEntityTypeConfiguration<Meeting>
{
    public void Configure(EntityTypeBuilder<Meeting> builder)
    {
        // Enum'lar metin olarak: veritabanında okunur ("Department", "Live")
        builder.Property(m => m.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.EndReason).HasConversion<string>().HasMaxLength(20);

        builder.Property(m => m.Title).HasMaxLength(120).IsRequired();

        // ÇAKIŞMA KORUMASI (izinlerdeki gibi xmin): yönetici devri, webhook ve "bitir" aynı anda gelirse
        // ikincisi eski veriyle yazamaz (DbUpdateConcurrencyException -> 409).
        builder.Property<uint>("Version").IsRowVersion();

        // Süren toplantılar listesi ve toplantı geçmişi (şirket + durum + başlangıç)
        builder.HasIndex(m => new { m.CompanyId, m.Status, m.StartedAt });

        builder.HasOne(m => m.Department)
            .WithMany()
            .HasForeignKey(m => m.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.CreatedBy)
            .WithMany()
            .HasForeignKey(m => m.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Owner)
            .WithMany()
            .HasForeignKey(m => m.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Company)
            .WithMany()
            .HasForeignKey(m => m.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}