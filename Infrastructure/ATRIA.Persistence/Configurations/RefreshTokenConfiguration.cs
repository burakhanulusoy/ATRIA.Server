using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        // SHA-256 hash'i hex olarak 64 karakter.
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();

        // Yenileme isteğinde token hash'iyle arıyoruz; index olunca arama hızlı olur. İki token aynı olamaz.
        builder.HasIndex(t => t.TokenHash).IsUnique();

        // Kullanıcı ilişkisi. Kullanıcılar silinmediği (kapatıldığı) için Restrict.
        // WithMany() boş: AppUser'da "token'larım" listesi tutmuyoruz.
        builder.HasOne(t => t.User)
               .WithMany()
               .HasForeignKey(t => t.UserId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}