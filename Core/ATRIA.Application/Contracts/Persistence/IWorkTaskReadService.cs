using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Contracts.Persistence;

// Görev listelerinin OKUMA sorguları (sayfalama, sayım, tarih aralığı).
// Neden repository değil? Sayfalama ve gruplayarak sayma EF Core işi; Application EF'i tanımaz (ILeaveReadService ile aynı sebep).
// Dönen görevler takip edilmez (AsNoTracking): sadece okunur, değiştirilmez.
public interface IWorkTaskReadService
{
    // Bir kişinin görevleri, sayfa sayfa. filter boşsa hepsi. "Gecikti" today'e göre hesaplanır.
    Task<(IReadOnlyList<WorkTask> Tasks, int TotalCount)> GetUserTasksPageAsync(
        Guid userId, WorkTaskFilter? filter, DateOnly today, int page, int pageSize, CancellationToken cancellationToken = default);

    // Bir kişinin bitiş tarihi [from, to] aralığındaki bütün görevleri, tarihe göre sıralı.
    // Görevlerim takvimi (bir ay) ve ileride izin talebindeki Atria Asistan uyarısı ("o tarihlerde bitecek 2 görevin var") kullanır.
    Task<IReadOnlyList<WorkTask>> GetUserTasksDueBetweenAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    // Filtre düğmelerinin sayıları (tek sorgu)
    Task<WorkTaskCounts> GetUserTaskCountsAsync(Guid userId, DateOnly today, CancellationToken cancellationToken = default);

    // Bir şirkette bitiş tarihi [from, to] aralığındaki YAPILACAK görevler (bütün kişiler).
    // Atria Asistan'ın sabah hatırlatmaları için hazır: "3 gün kalanlar" (from = to = bugün + 3) ve
    // "gecikenler" (from = DateOnly.MinValue, to = dün). Şirket ELLE verilir: Hangfire işi token'sız çalışır.
    Task<IReadOnlyList<WorkTask>> GetToDoTasksDueBetweenAsync(
        Guid companyId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);



    // Şirketteki onay bekleyen BÜTÜN toplantı görevleri (eskiden yeniye). Kimin onaylayacağını handler hesaplar
    // ve listeyi bakan kişiye göre süzer (onaylayıcı veritabanında tutulmaz, sorgu anında belirlenir).
    Task<IReadOnlyList<TaskApprovalRow>> GetAwaitingApprovalTasksAsync(CancellationToken cancellationToken = default);

    // Ekibin görevleri: verilen departmanlardaki kişilerin toplantı görevleri, sayfa sayfa (departmentIds null = bütün şirket).
    // Filtre ve sıralama Görevlerim'le aynı.
    Task<(IReadOnlyList<TeamTaskRow> Rows, int TotalCount)> GetTeamTasksPageAsync(
        IReadOnlyCollection<Guid>? departmentIds, WorkTaskFilter? filter, DateOnly today, int page, int pageSize,
        CancellationToken cancellationToken = default);



}