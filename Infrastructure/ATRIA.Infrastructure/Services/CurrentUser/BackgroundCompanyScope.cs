using ATRIA.Application.Contracts.Infrastructure;

namespace ATRIA.Infrastructure.Services.CurrentUser;

// IBackgroundCompanyScope'un uygulaması. Scoped: her DI kapsamının kendi değeri var, kapsam bitince unutulur.
// CurrentUserService, HTTP isteği yoksa şirketi buradan okur.
public class BackgroundCompanyScope : IBackgroundCompanyScope
{
    public Guid? CompanyId { get; private set; }

    public void Enter(Guid companyId)
    {
        // Bir kapsam tek şirket içindir: yanlışlıkla iki şirketin verisi aynı kapsamda karışmasın
        if (CompanyId is not null && CompanyId != companyId)
        {
            throw new InvalidOperationException("Bu kapsam başka bir şirket için açılmış. Her şirket için yeni kapsam açın.");
        }

        CompanyId = companyId;
    }
}