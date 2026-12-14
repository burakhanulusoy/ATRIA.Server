using ATRIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATRIA.Persistence.Configurations;

public class WorkTaskConfiguration : IEntityTypeConfiguration<WorkTask>
{
    public void Configure(EntityTypeBuilder<WorkTask> builder)
    {
        // Enum'lar metin olarak: veritabanında okunur ("Personal", "ToDo")
        builder.Property(t => t.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(30);

        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Note).HasMaxLength(2000);

        // Toplantı görevi
        builder.Property(t => t.MeetingState).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.RejectionReason).HasMaxLength(500);
        builder.Property(t => t.CancelRequestReason).HasMaxLength(500);
        builder.Property(t => t.ReviewNote).HasMaxLength(500);
        builder.HasIndex(t => t.MeetingId);   // Toplantının görev listesi

        // Görevlerim takvimi: kişinin görevleri bitiş tarihine göre
        builder.HasIndex(t => new { t.AssigneeId, t.DueDate });
        // Hatırlatmalar ve raporlar: şirketteki görevler duruma göre
        builder.HasIndex(t => new { t.CompanyId, t.Status });

        builder.HasOne(t => t.Assignee)
            .WithMany()
            .HasForeignKey(t => t.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AssignedBy)
            .WithMany()
            .HasForeignKey(t => t.AssignedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Meeting)
    .WithMany()
    .HasForeignKey(t => t.MeetingId)
    .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Company)
            .WithMany()
            .HasForeignKey(t => t.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}