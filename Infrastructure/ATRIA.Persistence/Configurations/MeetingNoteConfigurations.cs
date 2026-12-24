using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MeetingNoteSessionConfiguration : IEntityTypeConfiguration<MeetingNoteSession>
{
    public void Configure(EntityTypeBuilder<MeetingNoteSession> builder)
    {
        // ÇAKIŞMA KORUMASI (toplantıdaki gibi xmin): "Devam et" ile 5 dakika sonra durduran iş aynı anda gelirse
        // ikincisi eski veriyle yazamaz; iş yeniden denenir, tur değiştiği için bir şey yapmaz.
        builder.Property<uint>("Version").IsRowVersion();

        builder.Property(s => s.StopReason).HasConversion<string>().HasMaxLength(20);

        // Toplantı başına tek satır: aynı anda iki "Başlat" gelirse ikincisi yazılamaz
        builder.HasIndex(s => s.MeetingId).IsUnique();

        builder.HasOne(s => s.Meeting).WithMany().HasForeignKey(s => s.MeetingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Company).WithMany().HasForeignKey(s => s.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class MeetingNoteConsentConfiguration : IEntityTypeConfiguration<MeetingNoteConsent>
{
    public void Configure(EntityTypeBuilder<MeetingNoteConsent> builder)
    {
        builder.Property(c => c.Decision).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(c => new { c.MeetingId, c.UserId });
        builder.HasIndex(c => c.CreatedAt);   // Gece temizliği

        builder.HasOne<Meeting>().WithMany().HasForeignKey(c => c.MeetingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Company).WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}