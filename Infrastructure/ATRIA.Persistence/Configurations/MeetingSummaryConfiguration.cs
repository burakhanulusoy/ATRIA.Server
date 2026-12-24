using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MeetingSummaryConfiguration : IEntityTypeConfiguration<MeetingSummary>
{
    public void Configure(EntityTypeBuilder<MeetingSummary> builder)
    {
        // ÇAKIŞMA KORUMASI (toplantıdaki gibi xmin): iki sekmeden aynı anda düzeltilirse ya da yeniden denenirse ikincisi 409 alır
        builder.Property<uint>("Version").IsRowVersion();
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(s => s.MeetingId).IsUnique();

        builder.HasOne<Meeting>().WithMany().HasForeignKey(s => s.MeetingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.EditedBy).WithMany().HasForeignKey(s => s.EditedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Company).WithMany().HasForeignKey(s => s.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}