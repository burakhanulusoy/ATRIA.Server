using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class LeaveRequestHistoryConfiguration : IEntityTypeConfiguration<LeaveRequestHistory>
{
    public void Configure(EntityTypeBuilder<LeaveRequestHistory> builder)
    {
        builder.Property(h => h.Action).HasConversion<string>().HasMaxLength(30);
        builder.Property(h => h.Note).HasMaxLength(1000);

        // İşlemi yapanın o anki adı ve rolü (rol anahtarı en uzun "DepartmentManager", 17 karakter)
        builder.Property(h => h.ActorName).HasMaxLength(200);
        builder.Property(h => h.ActorRole).HasMaxLength(30);

        builder.HasIndex(h => h.LeaveRequestId);

        builder.HasOne(h => h.LeaveRequest)
            .WithMany(l => l.History)
            .HasForeignKey(h => h.LeaveRequestId)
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