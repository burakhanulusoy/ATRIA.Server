using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

// Şirketler silinmediği için bütün ilişkiler Restrict

public class AiLimitSettingsConfiguration : IEntityTypeConfiguration<AiLimitSettings>
{
    public void Configure(EntityTypeBuilder<AiLimitSettings> builder)
    {
        builder.ToTable("AiLimitSettings");

        builder.Property(s => s.TrialLimitUsd).HasPrecision(10, 2);
        builder.Property(s => s.StarterLimitUsd).HasPrecision(10, 2);
        builder.Property(s => s.StandardLimitUsd).HasPrecision(10, 2);
        builder.Property(s => s.EnterpriseLimitUsd).HasPrecision(10, 2);
        builder.Property(s => s.TotalLimitUsd).HasPrecision(10, 2);
    }
}

public class CompanyAiSettingConfiguration : IEntityTypeConfiguration<CompanyAiSetting>
{
    public void Configure(EntityTypeBuilder<CompanyAiSetting> builder)
    {
        builder.ToTable("CompanyAiSettings");

        builder.Property(s => s.CustomMonthlyLimitUsd).HasPrecision(10, 2);
        builder.HasIndex(s => s.CompanyId).IsUnique();   // Şirket başına tek satır

        builder.HasOne<Company>().WithMany().HasForeignKey(s => s.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AiConsentConfiguration : IEntityTypeConfiguration<AiConsent>
{
    public void Configure(EntityTypeBuilder<AiConsent> builder)
    {
        builder.ToTable("AiConsents");

        builder.Property(c => c.UserName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Decision).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(c => new { c.CompanyId, c.CreatedAt });

        builder.HasOne<Company>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AiExtraAllowanceConfiguration : IEntityTypeConfiguration<AiExtraAllowance>
{
    public void Configure(EntityTypeBuilder<AiExtraAllowance> builder)
    {
        builder.ToTable("AiExtraAllowances");

        builder.Property(e => e.AmountUsd).HasPrecision(10, 2);
        builder.HasIndex(e => new { e.CompanyId, e.Month });

        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AiLimitAlertConfiguration : IEntityTypeConfiguration<AiLimitAlert>
{
    public void Configure(EntityTypeBuilder<AiLimitAlert> builder)
    {
        builder.ToTable("AiLimitAlerts");

        builder.Property(a => a.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.LimitUsd).HasPrecision(10, 2);

        // Aynı uyarı iki kez gitmesin (aynı anda gelen iki istek dahil)
        builder.HasIndex(a => new { a.CompanyId, a.Kind, a.Period, a.LimitUsd }).IsUnique();

        builder.HasOne<Company>().WithMany().HasForeignKey(a => a.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}