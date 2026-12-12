using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        // Enum'lar metin olarak: veritabanında okunur ("Annual", "PendingManager")
        builder.Property(l => l.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.HalfDay).HasConversion<string>().HasMaxLength(20);

        builder.Property(l => l.Days).HasPrecision(5, 1);   // 999,5 güne kadar, tek ondalık
        builder.Property(l => l.Reason).HasMaxLength(1000);

        builder.Property(l => l.DocumentStorageKey).HasMaxLength(300);
        builder.Property(l => l.DocumentFileName).HasMaxLength(255);
        builder.Property(l => l.DocumentContentType).HasMaxLength(100);

        // ÇAKIŞMA KORUMASI (optimistic concurrency):
        // PostgreSQL her satırda gizli bir "xmin" sütunu tutar; satır her güncellendiğinde değeri değişir.
        // "Version" adında, entity'de görünmeyen (shadow) bir alanı ona bağlıyoruz. EF güncellerken
        // "UPDATE ... WHERE Id = @id AND xmin = @okuduğumDeğer" yazar. İki İK aynı talebi aynı anda onaylarsa
        // ikincinin okuduğu xmin artık eskidir, hiçbir satır güncellenmez ve EF DbUpdateConcurrencyException fırlatır
        // (GlobalExceptionHandler bunu 409'a çevirir). Yeni sütun AÇILMAZ, xmin zaten var.
        builder.Property<uint>("Version").IsRowVersion();

        // Kişinin izinleri tarihe göre (çakışma ve bakiye sorguları)
        builder.HasIndex(l => new { l.UserId, l.StartDate });
        // Onay bekleyenler listesi
        builder.HasIndex(l => new { l.CompanyId, l.Status });

        builder.HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.Company)
            .WithMany()
            .HasForeignKey(l => l.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}