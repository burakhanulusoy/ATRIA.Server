namespace ATRIA.Application.Features.Office.Results;

public class OfficeResult
{
    // Angular ilk açılışta bu katın sekmesini seçer. Müdürün departmanı yok: null, ilk kat seçilir.
    public Guid? CurrentUserDepartmentId { get; set; }
    public IReadOnlyList<FloorResult> Floors { get; set; } = [];   // Üst kattan alta
}