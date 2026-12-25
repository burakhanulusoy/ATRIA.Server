using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        // Sıra numarasını PostgreSQL verir (identity): her yeni satırda bir artar, iki mesaj aynı numarayı alamaz.
        // "ALWAYS": uygulama bu sütuna değer yazamaz; sadece veritabanı üretir.
        builder.Property(m => m.Sequence).UseIdentityAlwaysColumn();

        // Metin sınırsız (text): şifreli metin düz metinden uzun olur. Uzunluk sınırı validator'da (düz metin üzerinden).
        builder.Property(m => m.Content).HasColumnType("text").IsRequired();

        builder.Property(m => m.Kind).HasConversion<string>().HasMaxLength(20);

        // En sık sorgu: "bu sohbetin şu sıra numarasından önceki 50 mesajı" -> bu indeks tam olarak bunun için
        builder.HasIndex(m => new { m.ConversationId, m.Sequence });


        // Gece işi: "bu şirketin şu tarihten eski mesajları"
        builder.HasIndex(m => new { m.CompanyId, m.CreatedAt });

        builder.HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        // Kendine ilişki: bir mesaj başka bir mesajı yanıtlayabilir
        builder.HasOne(m => m.ReplyToMessage)
            .WithMany()
            .HasForeignKey(m => m.ReplyToMessageId)
            .OnDelete(DeleteBehavior.Restrict);

        // Arama notu -> arama (sohbette "Görüntülü görüşme · 12 dk")
        builder.HasOne(m => m.Call)
            .WithMany()
            .HasForeignKey(m => m.CallId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Company)
            .WithMany()
            .HasForeignKey(m => m.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}