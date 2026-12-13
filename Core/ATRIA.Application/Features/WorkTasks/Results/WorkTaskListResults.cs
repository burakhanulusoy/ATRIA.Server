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