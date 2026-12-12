using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class CompanyHolidayConfiguration : IEntityTypeConfiguration<CompanyHoliday>
{
    public void Configure(EntityTypeBuilder<CompanyHoliday> builder)
    {
        builder.Property(h => h.Name).HasMaxLength(100).IsRequired();

        // Bir şirkette aynı gün iki kez tatil olamaz (silinmişler hariç)
        builder.HasIndex(h => new { h.CompanyId, h.Date })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false");

        builder.HasOne(h => h.Company)
            .WithMany()
            .HasForeignKey(h => h.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}