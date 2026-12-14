using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class CallConfiguration : IEntityTypeConfiguration<Call>
{
    public void Configure(EntityTypeBuilder<Call> builder)
    {
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Outcome).HasConversion<string>().HasMaxLength(20);

        // ÇAKIŞMA KORUMASI (toplantıdaki gibi xmin): aranan "Aç" derken arayan vazgeçerse ya da 45 saniye işi çalışırsa
        // ikincisi eski veriyle yazamaz (DbUpdateConcurrencyException -> 409). Açılmış aramaya "cevapsız" yazılamaz.
        builder.Property<uint>("Version").IsRowVersion();

        // "Bu kişinin çalan ya da süren bir araması var mı?" (her aramada iki kez sorulur)
        builder.HasIndex(c => new { c.CallerId, c.Status });
        builder.HasIndex(c => new { c.CalleeId, c.Status });

        builder.HasOne(c => c.Conversation)
            .WithMany()
            .HasForeignKey(c => c.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Caller)
            .WithMany()
            .HasForeignKey(c => c.CallerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Callee)
            .WithMany()
            .HasForeignKey(c => c.CalleeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Company)
            .WithMany()
            .HasForeignKey(c => c.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}