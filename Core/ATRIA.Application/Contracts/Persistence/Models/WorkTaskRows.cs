using ATRIA.Domain.Enums;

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


// Onay bekleyen bir toplantı görevi + kişinin ve toplantının bilgisi ("Onay bekleyen görevler" listesi).
// Onaylayıcı burada yok: sorgu anında TaskApproverDirectory hesaplar (yönetici değişirse liste kendiliğinden değişir).
public record TaskApprovalRow(
    Guid TaskId,
    string Title,
    string? Note,
    DateOnly DueDate,
    DateTime? CompletedAt,
    Guid AssigneeId,
    string AssigneeFirstName,
    string AssigneeLastName,
    Guid? AssigneeDepartmentId,
    string? DepartmentName,
    Guid? AssignedById,
    Guid? MeetingId,
    string? MeetingTitle);

// Ekibin görevleri listesinin bir satırı (sadece toplantı görevleri; kişisel görevler kişinin kendisine özel)
public record TeamTaskRow(
    Guid TaskId,
    string Title,
    DateOnly DueDate,
    WorkTaskStatus Status,
    DateTime? CompletedAt,
    Guid AssigneeId,
    string AssigneeFirstName,
    string AssigneeLastName,
    string? DepartmentName,
    Guid? MeetingId,
    string? MeetingTitle);



