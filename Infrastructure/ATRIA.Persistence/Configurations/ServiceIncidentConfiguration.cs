using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class ServiceIncidentConfiguration : IEntityTypeConfiguration<ServiceIncident>
{
    public void Configure(EntityTypeBuilder<ServiceIncident> builder)
    {
        builder.ToTable("ServiceIncidents");

        builder.Property(i => i.Service).HasConversion<string>().HasMaxLength(30);
        builder.Property(i => i.Error).HasMaxLength(300);

        builder.HasIndex(i => i.StartedAt);
    }
}