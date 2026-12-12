using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class DeskGroupConfiguration : IEntityTypeConfiguration<DeskGroup>
{
    public void Configure(EntityTypeBuilder<DeskGroup> builder)
    {
        builder.Property(g => g.Name).HasMaxLength(50).IsRequired();

        // Katın gruplarını sırasıyla okumak için
        builder.HasIndex(g => new { g.DepartmentId, g.SortOrder });

        builder.HasOne(g => g.Department)
            .WithMany(d => d.DeskGroups)
            .HasForeignKey(g => g.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.Company)
            .WithMany()
            .HasForeignKey(g => g.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}