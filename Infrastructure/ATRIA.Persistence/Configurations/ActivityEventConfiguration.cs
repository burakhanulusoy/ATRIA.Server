using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class ActivityEventConfiguration : IEntityTypeConfiguration<ActivityEvent>
{
    public void Configure(EntityTypeBuilder<ActivityEvent> builder)
    {
        builder.Property(e => e.State).HasConversion<string>().HasMaxLength(20);

        // Kişinin günü (gece özeti, Bugünün akışı) ve "son kaydı ne?" (sunucu açılışı)
        builder.HasIndex(e => new { e.UserId, e.OccurredAt });

        // Şirketin günü (gece özeti şirket şirket) ve eski kayıt temizliği
        builder.HasIndex(e => new { e.CompanyId, e.OccurredAt });

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Company)
            .WithMany()
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}