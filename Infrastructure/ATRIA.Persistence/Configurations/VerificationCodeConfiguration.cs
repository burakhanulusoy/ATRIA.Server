using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class VerificationCodeConfiguration : IEntityTypeConfiguration<VerificationCode>
{
    public void Configure(EntityTypeBuilder<VerificationCode> builder)
    {
        builder.ToTable("VerificationCodes");

        // Amaç ve kanal metin olarak: veritabanında okununca anlaşılsın, enum'a yeni değer eklemek eskileri bozmasın
        builder.Property(c => c.Purpose).HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.Channel).HasConversion<string>().HasMaxLength(10);

        // HMAC-SHA256 hex olarak 64 karakter
        builder.Property(c => c.CodeHash).HasMaxLength(64).IsRequired();
        builder.Property(c => c.DestinationHash).HasMaxLength(64).IsRequired();

        // IpAddress (IPAddress) Npgsql'de kendiliğinden PostgreSQL "inet" tipine eşlenir.

        // Kişinin bu amaçtaki son kodu, 60 saniye kuralı ve saatlik / günlük sayım
        builder.HasIndex(c => new { c.UserId, c.Purpose, c.CreatedAt });

        // Aynı IP'den kaç farklı hesaba kod istendi (son 10 dakika)
        builder.HasIndex(c => new { c.IpAddress, c.CreatedAt });

        // Kullanıcılar silinmediği (kapatıldığı) için Restrict. AppUser'da "kodlarım" listesi tutmuyoruz.
        builder.HasOne(c => c.User)
               .WithMany()
               .HasForeignKey(c => c.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}