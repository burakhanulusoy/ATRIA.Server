using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Görev. Adı "Task" değil: C#'ın System.Threading.Tasks.Task sınıfıyla çakışırdı.
// Kişisel ve toplantı görevleri aynı tabloda; Görevlerim takvimi ikisini birlikte gösterir.
// Toplantıya bağlantı (MeetingId) ve toplantıdaki onay/red bilgisi Toplantılar modülünde eklenecek.
public class WorkTask : CompanyEntity
{
    // Görev kimde
    public Guid AssigneeId { get; set; }
    public AppUser Assignee { get; set; } = null!;

    // Görevi veren (toplantı görevinde toplantı sahibi). Kişisel görevde boş.
    public Guid? AssignedById { get; set; }
    public AppUser? AssignedBy { get; set; }

    public WorkTaskKind Kind { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }

    public DateOnly DueDate { get; set; }            // Bitiş tarihi (zorunlu: takvim buna göre çizilir)
    public WorkTaskStatus Status { get; set; }

    // "Yaptım" denen an (UTC). Geri alınınca boşalır. Zamanında mı yapıldı sorusu (raporlar) buna bakar.
    public DateTime? CompletedAt { get; set; }
}