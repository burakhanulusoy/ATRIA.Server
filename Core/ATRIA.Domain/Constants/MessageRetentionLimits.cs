namespace ATRIA.Domain.Constants;

// Mesajların saklanma süresinin sınırları (25 Aralık 2026 kararı). Alt sınır iş davalarındaki 5 yıllık süreye göre.
public static class MessageRetentionLimits
{
    public const int DefaultYears = 5;
    public const int MinYears = 5;
    public const int MaxYears = 10;

    // Süre kısaltılınca ve silme yeniden açılınca bu kadar gün beklenir: müdür bu sürede vazgeçebilir
    public const int WaitDays = 30;
}