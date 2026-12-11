namespace ATRIA.Application.Base;

// Sayfalı liste yanıtı. Kişiler, toplantı kayıtları, işlem kaydı gibi bütün uzun listeler bunu kullanacak.
// "17 kişiden 1–10 arası gösteriliyor" yazısı ve sayfa düğmeleri bu bilgilerle çizilir.
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int TotalCount { get; set; }      // Filtreye uyan TOPLAM kayıt (sadece bu sayfadakiler değil)
    public int Page { get; set; }            // 1'den başlar
    public int PageSize { get; set; }

    public int TotalPages
    {
        get
        {
            if (PageSize == 0)
            {
                return 0;
            }

            // Yukarı yuvarlama: 17 kayıt, sayfada 10 -> 2 sayfa
            return (int)Math.Ceiling(TotalCount / (double)PageSize);
        }
    }
}