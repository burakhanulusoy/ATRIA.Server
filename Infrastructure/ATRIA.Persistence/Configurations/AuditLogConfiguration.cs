using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

// İşlem kaydı tablosu. Şirket filtresi AppDbContext'te (bu tablo CompanyEntity değil, filtre elle veriliyor).
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        // Kayıt numarası: PostgreSQL üretir (GENERATED ALWAYS AS IDENTITY). Elle değer yazılamaz, sıra hep ileri gider
        // (geri alınan bir işlemin aldığı numara boş kalabilir; boşluk silme demek değildir).
        builder.Property(a => a.Number).UseIdentityAlwaysColumn();
        builder.HasIndex(a => a.Number).IsUnique();

        builder.Property(a => a.ActorKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Category).HasConversion<string>().HasMaxLength(30);
        builder.Property(a => a.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.TargetType).HasConversion<string>().HasMaxLength(30);

        builder.Property(a => a.ActorName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.ActorRole).HasMaxLength(40);
        builder.Property(a => a.EventCode).HasMaxLength(64).IsRequired();
        builder.Property(a => a.TargetName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.TargetDetail).HasMaxLength(200);
        builder.Property(a => a.Summary).HasMaxLength(500);
        builder.Property(a => a.Device).HasMaxLength(64);
        // IpAddress (IPAddress) Npgsql'de kendiliğinden PostgreSQL "inet" tipine eşlenir.

        // Önce / sonra listesi ve ek bilgiler ayrı tablo değil, kaydın içinde JSON (jsonb) sütun.
        builder.OwnsMany(a => a.Changes, changes => changes.ToJson());
        builder.OwnsMany(a => a.Details, details => details.ToJson());

        // Şirketin kayıtları, yeniden eskiye (liste ekranı) ve saklama süresi dolanların silinmesi
        builder.HasIndex(a => new { a.CompanyId, a.OccurredAt });

        // Bir IP'nin son dakikalardaki giriş denemeleri (yoğun deneme tespiti, her başarısız girişte çalışır)
        builder.HasIndex(a => new { a.IpAddress, a.OccurredAt });


        // Bir olayın bütün şirketlerdeki kayıtları (uygulama sahibinin Güvenlik sayfası, Y2)
        builder.HasIndex(a => new { a.EventCode, a.OccurredAt });

        // Şirket silinmez ama yine de kaydı olan şirket silinemesin
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(a => a.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}