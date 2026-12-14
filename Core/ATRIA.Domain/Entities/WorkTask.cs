using ATRIA.Domain.Entities.Common;
using ATRIA.Domain.Enums;

namespace ATRIA.Domain.Entities;

// Görev. Adı "Task" değil: C#'ın System.Threading.Tasks.Task sınıfıyla çakışırdı.
// Kişisel ve toplantı görevleri aynı tabloda; Görevlerim takvimi ikisini birlikte gösterir.
// Toplantı görevi toplantı sürerken sadece toplantının görev listesinde durur (MeetingState);
// toplantı bitince kabul edilenler kişiye düşer (ReleasedAt dolar) ve Görevlerim'de görünür.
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


    // ---------- Toplantı görevi (kişisel görevde hepsi boş) ----------
    public Guid? MeetingId { get; set; }
    public Meeting? Meeting { get; set; }

    public MeetingTaskState? MeetingState { get; set; }   // Toplantı sürerkenki durum: bekliyor, kabul, red, kaldırıldı, iptal
    public string? RejectionReason { get; set; }          // Son reddin gerekçesi (sadece yönetici ve kişi görür)
    public string? CancelRequestReason { get; set; }      // Doluysa: kişinin yanıt bekleyen iptal isteği ve gerekçesi

    // Toplantı bitince kişiye düştüğü an (UTC). Doluysa Görevlerim'de görünür ve artık değiştirilemez.
    public DateTime? ReleasedAt { get; set; }

    // Onaylayıcının son iade notu ("Onaylamadım, sunumdaki rakamları güncelle"). Kişi görev kartında görür;
    // görev onaylanınca temizlenir.
    public string? ReviewNote { get; set; }

    public ICollection<WorkTaskHistory> History { get; set; } = [];
}