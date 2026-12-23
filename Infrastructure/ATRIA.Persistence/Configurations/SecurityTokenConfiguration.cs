using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class SecurityTokenConfiguration : IEntityTypeConfiguration<SecurityToken>
{
    public void Configure(EntityTypeBuilder<SecurityToken> builder)
    {
        builder.ToTable("SecurityTokens");

        builder.Property(t => t.Purpose).HasConversion<string>().HasMaxLength(30);

        // SHA-256 hex olarak 64 karakter. Bilet özetiyle aranır; iki bilet aynı olamaz.
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();

        // Kişinin bu amaçtaki açık biletlerini iptal etmek için
        builder.HasIndex(t => new { t.UserId, t.Purpose });


        // "Bu işlemi ben yapmadım" sayfasının bilgisi (P8); IP inet sütunu
        builder.Property(t => t.ContextTitle).HasMaxLength(200);
        builder.Property(t => t.ContextDevice).HasMaxLength(200);


        // Giriş bileti: damga özeti 16 karakter (SecurityStampFingerprint)
        builder.Property(t => t.StampFingerprint).HasMaxLength(16);

        // Kullanıcılar silinmediği (kapatıldığı) için Restrict.
        builder.HasOne(t => t.User)
               .WithMany()
               .HasForeignKey(t => t.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}