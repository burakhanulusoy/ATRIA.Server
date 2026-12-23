using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class AiApiKeyConfiguration : IEntityTypeConfiguration<AiApiKey>
{
    public void Configure(EntityTypeBuilder<AiApiKey> builder)
    {
        builder.ToTable("AiApiKeys");

        builder.Property(k => k.Name).HasMaxLength(60).IsRequired();
        builder.Property(k => k.LastFour).HasMaxLength(4).IsRequired();
        builder.Property(k => k.EncryptedValue).HasMaxLength(1000);
        builder.Property(k => k.AddedByName).HasMaxLength(200).IsRequired();
    }
}

public class AiModelSettingConfiguration : IEntityTypeConfiguration<AiModelSetting>
{
    public void Configure(EntityTypeBuilder<AiModelSetting> builder)
    {
        builder.ToTable("AiModelSettings");

        builder.Property(s => s.Job).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Model).HasMaxLength(100).IsRequired();
        builder.Property(s => s.FallbackModel).HasMaxLength(100);

        // En pahalı 1.000 dolar, en ucuz 0,000001 dolar
        builder.Property(s => s.InputPrice).HasPrecision(10, 6);
        builder.Property(s => s.OutputPrice).HasPrecision(10, 6);
    }
}

public class AiUsageRecordConfiguration : IEntityTypeConfiguration<AiUsageRecord>
{
    public void Configure(EntityTypeBuilder<AiUsageRecord> builder)
    {
        builder.ToTable("AiUsageRecords");

        builder.Property(r => r.Job).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Model).HasMaxLength(100).IsRequired();
        builder.Property(r => r.ApiKeyName).HasMaxLength(60).IsRequired();

        builder.Property(r => r.AudioSeconds).HasPrecision(12, 3);
        builder.Property(r => r.InputPrice).HasPrecision(10, 6);
        builder.Property(r => r.OutputPrice).HasPrecision(10, 6);
        builder.Property(r => r.CostUsd).HasPrecision(14, 8);

        // Şirketin bu ayki harcaması, bütün şirketlerin bu ayki harcaması, anahtarın toplamı
        builder.HasIndex(r => new { r.CompanyId, r.CreatedAt });
        builder.HasIndex(r => r.CreatedAt);
        builder.HasIndex(r => r.ApiKeyId);

        // Şirketler silinmediği için Restrict
        builder.HasOne<Company>()
               .WithMany()
               .HasForeignKey(r => r.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}