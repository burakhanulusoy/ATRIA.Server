namespace ATRIA.Application.Features.Office.Results;

// Bir masa grubu. Desks dizisinin uzunluğu = masa sayısı; boş masa null.
// Örnek: [Ahmet, Mert, Selin, null] -> 3 kişi, 1 boş masa
public class DeskGroupResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<OfficePersonResult?> Desks { get; set; } = [];
}