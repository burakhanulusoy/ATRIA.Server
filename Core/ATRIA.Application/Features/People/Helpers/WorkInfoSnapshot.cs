using ATRIA.Application.Constants;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.People.Helpers;

// İş bilgilerinin işlem kaydı için anlık hali (departman ve rol hariç: onları handler ayrıca yazar).
// Değerler kayıtta okunur metin olarak durur: "Tam zamanlı", "14 Şubat 2024", "20 gün".
public record WorkInfoSnapshot(
    string Title,
    string? StartDate,
    string? WorkType,
    string? ContractType,
    string? ContractEndDate,
    string AnnualLeaveDays)
{
    public static WorkInfoSnapshot Take(AppUser user, EmployeeProfile profile)
    {
        return new WorkInfoSnapshot(
            user.Title,
            AuditValueFormat.Date(profile.StartDate),
            AuditValueFormat.Text(DisplayNames.ForWorkType(profile.WorkType)),
            AuditValueFormat.Text(DisplayNames.ForContractType(profile.ContractType)),
            AuditValueFormat.Date(profile.ContractEndDate),
            AuditValueFormat.Days(profile.AnnualLeaveDays));
    }

    // Bu (önceki) halden "after"a ne değişti
    public void TrackChangesTo(WorkInfoSnapshot after, AuditChangeList changes)
    {
        changes.Track("Ünvan", AuditValueFormat.Text(Title), AuditValueFormat.Text(after.Title));
        changes.Track("İşe başlama", StartDate, after.StartDate);
        changes.Track("Çalışma şekli", WorkType, after.WorkType);
        changes.Track("Sözleşme", ContractType, after.ContractType);
        changes.Track("Sözleşme bitişi", ContractEndDate, after.ContractEndDate);
        changes.Track("Yıllık izin hakkı", AnnualLeaveDays, after.AnnualLeaveDays);
    }
}