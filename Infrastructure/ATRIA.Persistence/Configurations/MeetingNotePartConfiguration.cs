using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MeetingNotePartConfiguration : IEntityTypeConfiguration<MeetingNotePart>
{
    public void Configure(EntityTypeBuilder<MeetingNotePart> builder)
    {
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Seconds).HasPrecision(6, 2);

        // Aynı parça iki kez gelirse ikincisi yazılamaz
        builder.HasIndex(p => new { p.MeetingId, p.UserId, p.PartId }).IsUnique();
        builder.HasIndex(p => p.CreatedAt);   // Saatlik silme

        builder.HasOne<Meeting>().WithMany().HasForeignKey(p => p.MeetingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Company).WithMany().HasForeignKey(p => p.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}