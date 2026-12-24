using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class AssistantDailyUsageConfiguration : IEntityTypeConfiguration<AssistantDailyUsage>
{
    public void Configure(EntityTypeBuilder<AssistantDailyUsage> builder)
    {
        // Kişi ve gün başına tek satır: aynı anda gelen iki soru iki satır açamaz
        builder.HasIndex(u => new { u.UserId, u.Day }).IsUnique();
        builder.HasIndex(u => u.Day);   // Gece temizliği

        builder.HasOne<AppUser>().WithMany().HasForeignKey(u => u.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(u => u.Company).WithMany().HasForeignKey(u => u.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}