using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Leaves.Services;

// Yıllık izin HAKKI değişikliği (Kişiler > İş bilgileri ekranından). Kural tek yerde:
//   - Gerekçe zorunlu; değişiklik geçmişe yazılır (eski/yeni gün, geçerli olduğu yıl, değiştirenin o anki adı ve rolü).
//   - Kişi kendi hakkını değiştiremez.
//   - Yeni hak bu yıldan ya da gelecek yıldan itibaren geçerli olur; geçmiş yıllar ve devir bozulmaz.
// İki adım: önce ValidateChangeAsync (kural), sonra AddChange (kayıt). Handler ikisinin arasında karar verir.
public class LeaveEntitlementService(
    IRepository<LeaveEntitlementChange> changeRepository,
    LeaveHistoryFactory historyFactory)
{
    // Değişiklik yapılabilir mi?
    public async Task<BaseResult<bool>> ValidateChangeAsync(AppUser user, int? effectiveYear, string? reason, Guid actorId)
    {
        if (user.Id == actorId)
        {
            return BaseResult<bool>.Forbidden("Kendi yıllık izin hakkınızı değiştiremezsiniz. Başka bir İK ya da müdür değiştirir.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return BaseResult<bool>.Fail("AnnualLeaveChangeReason", "Yıllık izin hakkı değişirken gerekçe zorunludur.", ErrorType.Validation);
        }

        // Değişiklikler yıl sırasıyla ilerler: 2028'den geçerli bir değişiklikten sonra 2027'den geçerli değişiklik girilemez
        // (aksi halde "hangi yıl hangi hak geçerliydi" zinciri bozulur)
        int year = effectiveYear ?? LeaveRules.TodayInTurkey().Year;
        var previousChanges = await changeRepository.GetWhereAsync(c => c.UserId == user.Id);

        if (previousChanges.Count > 0 && year < previousChanges.Max(c => c.EffectiveYear))
        {
            return BaseResult<bool>.Conflict($"Son değişiklik {previousChanges.Max(c => c.EffectiveYear)} yılından itibaren geçerli. Yeni değişiklik daha önceki bir yıldan başlayamaz.");
        }

        return BaseResult<bool>.Success(true);
    }

    // Değişiklik kaydını hazırlar ve ekler. SaveChanges ÇAĞIRMAZ: kayıt, iş bilgilerinin kaydıyla
    // AYNI işlemde yazılır (biri olmazsa diğeri de olmaz). Önce ValidateChangeAsync çağrılmış olmalı.
    public async Task<LeaveEntitlementChange> AddChangeAsync(AppUser user, int oldDays, int newDays, int? effectiveYear, string reason, Guid actorId)
    {
        LeaveActor actor = await historyFactory.GetActorAsync(actorId);

        var change = new LeaveEntitlementChange
        {
            CompanyId = user.CompanyId!.Value,
            UserId = user.Id,
            OldDays = oldDays,
            NewDays = newDays,
            EffectiveYear = effectiveYear ?? LeaveRules.TodayInTurkey().Year,
            Reason = reason.Trim(),
            ChangedById = actorId,
            ChangedByName = actor.Name,
            ChangedByRole = actor.Role
        };

        changeRepository.Add(change);
        return change;
    }
}