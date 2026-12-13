using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class LeaveEntitlementChangeConfiguration : IEntityTypeConfiguration<LeaveEntitlementChange>
{
    public void Configure(EntityTypeBuilder<LeaveEntitlementChange> builder)
    {
        builder.Property(c => c.Reason).HasMaxLength(500).IsRequired();
        builder.Property(c => c.ChangedByName).HasMaxLength(200);
        builder.Property(c => c.ChangedByRole).HasMaxLength(30);

        // Bakiye hesabı kişinin bütün değişikliklerini yıla göre okur
        builder.HasIndex(c => new { c.UserId, c.EffectiveYear });

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.ChangedBy)
            .WithMany()
            .HasForeignKey(c => c.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Company)
            .WithMany()
            .HasForeignKey(c => c.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}