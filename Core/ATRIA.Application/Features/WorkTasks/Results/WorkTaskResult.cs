using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.WorkTasks.Results;

// Bir görevin ekrandaki hali (Görevlerim takvimi, listesi ve görev kartı)
public class WorkTaskResult
{
    public Guid Id { get; set; }
    public WorkTaskKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateOnly DueDate { get; set; }
    public WorkTaskStatus Status { get; set; }
    public bool IsOverdue { get; set; }            // Sorgu anında hesaplanır: Yapılacak ve bitiş tarihi geçmiş
    public DateTime? CompletedAt { get; set; }     // "Yaptım" denen an
    public DateTime CreatedAt { get; set; }
}