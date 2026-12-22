using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class ServiceHealthSampleConfiguration : IEntityTypeConfiguration<ServiceHealthSample>
{
    public void Configure(EntityTypeBuilder<ServiceHealthSample> builder)
    {
        builder.ToTable("ServiceHealthSamples");

        // Metin olarak: veritabanında okununca anlaşılsın, araya servis eklemek eskileri bozmasın
        builder.Property(s => s.Service).HasConversion<string>().HasMaxLength(30);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Error).HasMaxLength(300);

        // Son 7 günü okuma ve eskileri silme
        builder.HasIndex(s => s.CheckedAt);
    }
}