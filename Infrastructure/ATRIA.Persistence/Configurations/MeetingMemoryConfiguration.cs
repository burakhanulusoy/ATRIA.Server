using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MeetingMemoryConfiguration : IEntityTypeConfiguration<MeetingMemory>
{
    public void Configure(EntityTypeBuilder<MeetingMemory> builder)
    {
        builder.Property(m => m.Model).HasMaxLength(120);
        builder.Property(m => m.Vectors).HasColumnType("text").IsRequired();
        builder.HasIndex(m => m.MeetingId).IsUnique();

        builder.HasOne<Meeting>().WithMany().HasForeignKey(m => m.MeetingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Company).WithMany().HasForeignKey(m => m.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}