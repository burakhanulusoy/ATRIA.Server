using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class LeaveBalanceAdjustmentConfiguration : IEntityTypeConfiguration<LeaveBalanceAdjustment>
{
    public void Configure(EntityTypeBuilder<LeaveBalanceAdjustment> builder)
    {
        builder.Property(a => a.Days).HasPrecision(5, 1);
        builder.Property(a => a.Reason).HasMaxLength(500).IsRequired();

        builder.HasIndex(a => new { a.UserId, a.Year });

        builder.HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.AdjustedBy)
            .WithMany()
            .HasForeignKey(a => a.AdjustedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Company)
            .WithMany()
            .HasForeignKey(a => a.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.AdjustedByName).HasMaxLength(200);   // (YENİ)
        builder.Property(a => a.AdjustedByRole).HasMaxLength(30);    // (YENİ)
    }
}