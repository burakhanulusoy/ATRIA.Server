using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MeetingParticipantConfiguration : IEntityTypeConfiguration<MeetingParticipant>
{
    public void Configure(EntityTypeBuilder<MeetingParticipant> builder)
    {
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.LiveKitSessionId).HasMaxLength(64);   // LiveKit'in "PA_xxxxxxxx" biçimindeki numarası

        // Bir kişi bir toplantıda tek satır (tekrar bağlanınca aynı satır güncellenir)
        builder.HasIndex(p => new { p.MeetingId, p.UserId }).IsUnique();

        // "Bu kişi şu an hangi toplantıda?" (tek toplantı kuralı ve ofisteki Toplantıda durumu)
        builder.HasIndex(p => new { p.UserId, p.IsConnected });

        builder.HasOne(p => p.Meeting)
            .WithMany(m => m.Participants)
            .HasForeignKey(p => p.MeetingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Company)
            .WithMany()
            .HasForeignKey(p => p.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}