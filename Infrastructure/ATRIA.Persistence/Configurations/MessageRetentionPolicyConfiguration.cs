using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MessageRetentionPolicyConfiguration : IEntityTypeConfiguration<MessageRetentionPolicy>
{
    public void Configure(EntityTypeBuilder<MessageRetentionPolicy> builder)
    {
        builder.ToTable("MessageRetentionPolicies");

        builder.Property(p => p.ChangedByName).HasMaxLength(200);
        builder.HasIndex(p => p.CompanyId).IsUnique();   // Şirket başına tek satır

        builder.HasOne<Company>().WithMany().HasForeignKey(p => p.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}