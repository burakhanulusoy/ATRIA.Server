namespace ATRIA.Application.Features.Office.Results;

// Bir kat (departman)
public class FloorResult
{
    public Guid DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public int PeopleCount { get; set; }
    public bool CanEditLayout { get; set; }                                // "Kat düzenini değiştir" görünsün mü?
    public IReadOnlyList<DeskGroupResult> Groups { get; set; } = [];
    public IReadOnlyList<OfficePersonResult> Unseated { get; set; } = [];  // Masası olmayanlar: "Diğer"
}