using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Results;

// Bilgiler Users (departman, ünvan), UserRoles (rol) ve EmployeeProfiles (sözleşme, izin) tablolarından gelir.
public class WorkInfoResult
{
    public Guid Id { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Role { get; set; }                     // Henüz seçilmediyse null

    public DateOnly? StartDate { get; set; }
    public WorkType? WorkType { get; set; }
    public ContractType? ContractType { get; set; }
    public DateOnly? ContractEndDate { get; set; }
    public int AnnualLeaveDays { get; set; }

    // İŞLEMİ YAPANIN verebileceği roller. Angular rol seçeneklerini buna göre gösterir.
    // Angular rol adına bakarak "müdür mü?" diye karar vermez; ne yapabileceğini backend söyler (rol yaklaşımımız).
    public IReadOnlyList<string> AssignableRoles { get; set; } = [];
}