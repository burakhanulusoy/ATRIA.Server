using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class EmployeeProfileConfiguration : IEntityTypeConfiguration<EmployeeProfile>
{
    public void Configure(EntityTypeBuilder<EmployeeProfile> builder)
    {
        builder.ToTable("EmployeeProfiles");

        builder.Property(p => p.NationalId).HasMaxLength(11);
        builder.Property(p => p.Address).HasMaxLength(500);
        builder.Property(p => p.EmergencyContactName).HasMaxLength(200);
        builder.Property(p => p.EmergencyContactPhone).HasMaxLength(20);

        // Enum'lar metin olarak ("FullTime", "Indefinite"...)
        builder.Property(p => p.EmergencyContactRelation).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.WorkType).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.ContractType).HasConversion<string>().HasMaxLength(20);

        // Bir şirkette aynı T.C. no iki kişide olamaz.
        // Filtre: boş olanlar (henüz girilmemiş taslaklar) ve silinmişler bu kurala dahil değil.
        builder.HasIndex(p => new { p.CompanyId, p.NationalId })
               .IsUnique()
               .HasFilter("\"NationalId\" IS NOT NULL AND \"IsDeleted\" = false");

        // BİRE BİR: her profil bir kullanıcıya, her kullanıcının en fazla bir profili.
        // HasForeignKey<EmployeeProfile>: yabancı anahtar (UserId) profil tablosunda duruyor.
        // Bire bir ilişkide EF, UserId üzerine kendiliğinden benzersiz index koyar (bir kullanıcıya iki profil olamaz).
        builder.HasOne(p => p.User)
               .WithOne(u => u.Profile)
               .HasForeignKey<EmployeeProfile>(p => p.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        // Şirket ilişkisi. Company'de "profiller" listesi tutmuyoruz, karşı taraf boş.
        builder.HasOne(p => p.Company)
               .WithMany()
               .HasForeignKey(p => p.CompanyId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}