using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

// Companies tablosunun ayarları: sütun uzunlukları, zorunluluklar, index'ler.
public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        // Kimlik
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.Code).HasMaxLength(20).IsRequired();
        builder.HasIndex(c => c.Code).IsUnique();   // Şirket kodu benzersiz: girişte şirketi bununla buluyoruz
        builder.Property(c => c.Sector).HasMaxLength(100).IsRequired();
        builder.Property(c => c.TaxOffice).HasMaxLength(100).IsRequired();
        builder.Property(c => c.TaxNumber).HasMaxLength(11).IsRequired();   // Vergi no 10 hane, şahıs şirketinde T.C. no 11 hane

        // Logo ve iletişim
        builder.Property(c => c.LogoUrl).HasMaxLength(500);   // İsteğe bağlı, IsRequired yok
        builder.Property(c => c.Phone).HasMaxLength(20).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(256).IsRequired();
        builder.Property(c => c.Address).HasMaxLength(500).IsRequired();

        // Enum'lar veritabanında SAYI değil METİN olarak dursun ("Active", "Trial").
        // Veritabanına baktığında 2'nin ne demek olduğunu düşünmezsin; enum'a araya yeni değer eklenirse de eski kayıtlar bozulmaz.
        builder.Property(c => c.Plan).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);


        // Askıya alma (O2): neden metin olarak ("PaymentMissing"), not en fazla 500 karakter
        builder.Property(c => c.SuspensionReason).HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.SuspensionNote).HasMaxLength(500);

        // WorkDays [Flags] olduğu için SAYI olarak kalır (31 = Pzt-Cum). Metne çevrilirse "Monday, Tuesday..." olur ve sorgulaması zorlaşır.
    }
}