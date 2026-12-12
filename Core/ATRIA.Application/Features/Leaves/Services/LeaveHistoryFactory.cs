using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Services;

// Talep geçmişine yazılacak satırı TEK yerde üretir: talep açma, onay, ret, belge ekleme/kaldırma
// (ve 6. adımda iptal, kısaltma) hep bunu kullanır. Böylece hiçbir handler adı ve rolü yazmayı unutamaz.
public class LeaveHistoryFactory(UserManager<AppUser> userManager)
{
    // İşlemi yapanın adı ve rolü O ANKİ haliyle satıra kopyalanır.
    // Kişinin rolü yarın değişse bile bu satır "işlemi kim, hangi sıfatla yaptı" sorusuna doğru cevap verir.
    public async Task<LeaveRequestHistory> CreateAsync(LeaveRequest leave, LeaveAction action, Guid actorId, string? note)
    {
        // FindByIdAsync önce EF'in elindeki (aynı istekte zaten yüklenmiş) kullanıcıya bakar;
        // handler kullanıcıyı daha önce yüklediyse veritabanına ikinci kez gitmez.
        AppUser actor = await userManager.FindByIdAsync(actorId.ToString())
            ?? throw new InvalidOperationException($"İşlemi yapan kullanıcı bulunamadı: {actorId}");

        // Atria'da her kişinin tek rolü var
        IList<string> roles = await userManager.GetRolesAsync(actor);

        return new LeaveRequestHistory
        {
            CompanyId = leave.CompanyId,
            LeaveRequestId = leave.Id,
            Action = action,
            ActorId = actor.Id,
            ActorName = actor.FullName,
            ActorRole = roles.FirstOrDefault() ?? string.Empty,
            Note = note
        };
    }
}