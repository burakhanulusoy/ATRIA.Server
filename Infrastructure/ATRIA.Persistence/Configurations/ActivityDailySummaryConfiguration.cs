using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class ActivityDailySummaryConfiguration : IEntityTypeConfiguration<ActivityDailySummary>
{
    public void Configure(EntityTypeBuilder<ActivityDailySummary> builder)
    {
        // Kişi başına günde TEK satır (gece işi aynı günü tekrar özetlerse önce siler, sonra yazar)
        builder.HasIndex(s => new { s.UserId, s.Date }).IsUnique();

        // Şirket raporu (dönem) ve eski özet temizliği
        builder.HasIndex(s => new { s.CompanyId, s.Date });

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Company)
            .WithMany()
            .HasForeignKey(s => s.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}