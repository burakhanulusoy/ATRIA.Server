namespace ATRIA.Application.Features.Leaves.Helpers;

// Kişinin izin bakiyesini kullanan işlemlerin ortak kilidi: talep açma ve İK düzeltmesi aynı kişide aynı anda çalışmaz
public static class LeaveLocks
{
    public static string ForBalanceOf(Guid userId)
    {
        return $"leave-balance:{userId}";
    }
}