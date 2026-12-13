namespace ATRIA.Application.Contracts.Persistence.Models;

// Görevlerim listesinin filtresi (boş = hepsi). "Gecikti" bir durum değil, hesaplanan bir görünüm:
//   ToDo      : Yapılacak ve bitiş tarihi bugün ya da sonrası (gecikenler HARİÇ)
//   Overdue   : Yapılacak ve bitiş tarihi geçmiş
// Böylece dört filtrenin sayıları toplanınca "Hepsi" çıkar; bir görev iki filtrede birden görünmez.
public enum WorkTaskFilter
{
    ToDo = 1,
    AwaitingApproval = 2,
    Overdue = 3,
    Done = 4
}

// Filtre düğmelerinin yanındaki sayılar
public record WorkTaskCounts(int ToDo, int AwaitingApproval, int Overdue, int Done);