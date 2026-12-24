using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class AssistantAnswerRatingConfiguration : IEntityTypeConfiguration<AssistantAnswerRating>
{
    public void Configure(EntityTypeBuilder<AssistantAnswerRating> builder)
    {
        builder.Property(r => r.Rating).HasConversion<string>().HasMaxLength(20);

        // Mesaja foreign key YOK: mesaj 90 günde ya da "Sohbeti temizle" ile silinir, oy kalır
        builder.HasIndex(r => r.MessageId).IsUnique();
        builder.HasIndex(r => r.CreatedAt);   // Masraf sayfasının ayı

        builder.HasOne(r => r.Company).WithMany().HasForeignKey(r => r.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}