using ATRIA.Application.Contracts.Persistence;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.People.Services;

// Açılacak hesaba yer var mı? Önce departmanın kapasitesi, sonra şirketin kullanıcı sınırı.
// Hesap açma ve kapatılan hesabı yeniden açma kullanır.
public class SeatChecker(IUserReadService userReadService)
{
    // department.Users yüklü olmalı. Dönen metin doluysa yer yok, nedeni odur.
    public async Task<string?> FindProblemAsync(Company company, Department department, CancellationToken cancellationToken)
    {
        int departmentSeats = department.Users.Count(u => u.Status is AccountStatus.Active or AccountStatus.PendingFirstLogin);
        if (departmentSeats >= department.Capacity)
        {
            return $"{department.Name} departmanı dolu ({department.Capacity} kişi). Kapasiteyi Departmanlar sayfasından artırabilirsiniz.";
        }

        int companySeats = await userReadService.CountSeatHoldersAsync(company.Id, cancellationToken);
        if (companySeats >= company.UserLimit)
        {
            return $"Şirketinizin kullanıcı sınırına ulaşıldı ({company.UserLimit} kişi). Paketinizi yükseltmek için Atria ile iletişime geçin.";
        }

        return null;
    }
}