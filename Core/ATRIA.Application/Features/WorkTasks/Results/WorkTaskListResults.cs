using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.WorkTasks.Results;

// Görevlerim takvimi: o ayın görevleri (bitiş tarihine göre sıralı). Angular her görevi DueDate gününe koyar.
// Toplantılar modülünde görevler toplantıya göre gruplanacak ("Sprint Planlama'dan görevlerin").
public class MyTaskCalendarResult
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<WorkTaskResult> Tasks { get; set; } = [];
}

// Filtre düğmelerinin sayıları: Hepsi (Total), Yapılacak, Onay bekliyor, Gecikti, Yapıldı
public class WorkTaskSummaryResult
{
    public int ToDo { get; set; }               // Gecikenler hariç
    public int AwaitingApproval { get; set; }
    public int Overdue { get; set; }
    public int Done { get; set; }
    public int Total { get; set; }              // Dördünün toplamı
}


// "Onay bekleyen görevler" listesinin bir satırı (onaylayıcıya göre süzülmüş)
public class TaskApprovalResult
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }      // "Yaptım" dediği an
    public bool CompletedLate { get; set; }         // Bitiş tarihinden sonra mı "Yaptım" dedi
    public Guid AssigneeId { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
}

// Ekibin görevleri listesinin bir satırı
public class TeamTaskResult
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public WorkTaskStatus Status { get; set; }
    public bool IsOverdue { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool CompletedLate { get; set; }
    public Guid AssigneeId { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public Guid? MeetingId { get; set; }
    public string? MeetingTitle { get; set; }
}