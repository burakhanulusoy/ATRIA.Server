using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class AssistantMessageConfiguration : IEntityTypeConfiguration<AssistantMessage>
{
    public void Configure(EntityTypeBuilder<AssistantMessage> builder)
    {
        // Numarayı PostgreSQL verir, uygulama yazamaz (mesajlardaki gibi)
        builder.Property(m => m.Sequence).UseIdentityAlwaysColumn();

        builder.Property(m => m.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(m => m.Content).HasColumnType("text").IsRequired();

        builder.HasIndex(m => new { m.UserId, m.Sequence });   // Kişinin sohbeti
        builder.HasIndex(m => m.CreatedAt);                    // 90 gün temizliği

        builder.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(m => m.AboutUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Company).WithMany().HasForeignKey(m => m.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}