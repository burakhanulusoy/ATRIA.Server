using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MessageReactionConfiguration : IEntityTypeConfiguration<MessageReaction>
{
    public void Configure(EntityTypeBuilder<MessageReaction> builder)
    {
        builder.Property(r => r.Emoji).HasMaxLength(32).IsRequired();

        // Aynı kişi aynı mesaja aynı emojiyi bir kez. Filtre: geri alınan (soft delete) tepkiler kurala dahil değil,
        // yoksa geri alıp tekrar basınca tekil indeks hata verirdi.
        builder.HasIndex(r => new { r.MessageId, r.UserId, r.Emoji })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false");

        builder.HasOne(r => r.Message)
            .WithMany(m => m.Reactions)
            .HasForeignKey(r => r.MessageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Company)
            .WithMany()
            .HasForeignKey(r => r.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}