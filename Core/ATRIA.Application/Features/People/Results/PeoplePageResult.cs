using ATRIA.Application.Base;

namespace ATRIA.Application.Features.People.Results;

// Ortak sayfalı sonuç + Kişiler sayfasına özel bilgi
public class PeoplePageResult : PagedResult<PersonListItemResult>
{
    public int DraftCount { get; set; }    // "Taslaklar" düğmesindeki rozet (filtreden bağımsız)
}