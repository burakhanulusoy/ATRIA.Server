namespace ATRIA.Application.Features.Departments.Results;

// "Departmanlar" ekranındaki bir departman kartı + detayı.
public class DepartmentResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;   // "Maliye"
    public int Floor { get; set; }                     // 2 → ekranda "Kat 2"
    public int Capacity { get; set; }                  // 8
    public int UserCount { get; set; }                 // 5 → ekranda "5 / 8 kişi"

    // Yönetici. Yeni açılan departmanda boş olabilir.
    public DepartmentMemberResult? Manager { get; set; }

    // Departmandaki kişiler (detay panelindeki liste).
    public List<DepartmentMemberResult> Members { get; set; } = new List<DepartmentMemberResult>();
}