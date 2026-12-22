using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class SupportMessageConfiguration : IEntityTypeConfiguration<SupportMessage>
{
    public void Configure(EntityTypeBuilder<SupportMessage> builder)
    {
        builder.Property(m => m.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.AuthorName).HasMaxLength(200).IsRequired();
        builder.Property(m => m.AuthorTitle).HasMaxLength(200);

        // Sınırsız (text): şifreli metin düz metinden uzundur. Uzunluk sınırı doğrulayıcıda, düz metin üzerinden.
        builder.Property(m => m.EncryptedContent).HasColumnType("text").IsRequired();

        builder.HasIndex(m => new { m.TicketId, m.SentAt });

        // Saklama süresi dolan talep silinince mesajları ve dosya kayıtları da silinir
        builder.HasOne(m => m.Ticket)
            .WithMany()
            .HasForeignKey(m => m.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(m => m.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}