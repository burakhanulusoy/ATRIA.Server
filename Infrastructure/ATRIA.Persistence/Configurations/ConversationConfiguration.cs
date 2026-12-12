using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.Name).HasMaxLength(80);
        builder.Property(c => c.Description).HasMaxLength(300);
        builder.Property(c => c.DirectKey).HasMaxLength(80);

        // Her şirkette TEK genel kanal
        builder.HasIndex(c => new { c.CompanyId, c.Type })
            .IsUnique()
            .HasFilter("\"Type\" = 'CompanyChannel' AND \"IsDeleted\" = false");

        // Her departmanın TEK kanalı (arşivlenenler hariç)
        builder.HasIndex(c => new { c.CompanyId, c.DepartmentId })
            .IsUnique()
            .HasFilter("\"Type\" = 'DepartmentChannel' AND \"IsDeleted\" = false");

        // İki kişi arasında TEK özel sohbet
        builder.HasIndex(c => new { c.CompanyId, c.DirectKey })
            .IsUnique()
            .HasFilter("\"DirectKey\" IS NOT NULL");

        builder.HasOne(c => c.Department)
            .WithMany()
            .HasForeignKey(c => c.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Company)
            .WithMany()
            .HasForeignKey(c => c.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}