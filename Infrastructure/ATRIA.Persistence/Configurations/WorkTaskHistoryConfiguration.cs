using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class WorkTaskHistoryConfiguration : IEntityTypeConfiguration<WorkTaskHistory>
{
    public void Configure(EntityTypeBuilder<WorkTaskHistory> builder)
    {
        builder.Property(h => h.Action).HasConversion<string>().HasMaxLength(30);
        builder.Property(h => h.ActorName).HasMaxLength(200);
        builder.Property(h => h.Note).HasMaxLength(500);

        builder.HasIndex(h => h.WorkTaskId);

        builder.HasOne(h => h.WorkTask)
            .WithMany(t => t.History)
            .HasForeignKey(h => h.WorkTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.Actor)
            .WithMany()
            .HasForeignKey(h => h.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(h => h.Company)
            .WithMany()
            .HasForeignKey(h => h.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}