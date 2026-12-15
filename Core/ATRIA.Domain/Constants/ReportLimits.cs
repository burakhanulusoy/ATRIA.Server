namespace ATRIA.Domain.Constants;

// Rapor ayarlarının sınırları (15 Aralık 2026 kararı). Şirket ayarı bu aralıkta olmalı.
public static class ReportLimits
{
    // "Uzakta" sayılma süresi (dakika)
    public const int DefaultAwayAfterMinutes = 15;
    public const int MinAwayAfterMinutes = 10;
    public const int MaxAwayAfterMinutes = 60;

    // Ham aktiflik kayıtları (gün)
    public const int MinActivityRetentionDays = 30;
    public const int MaxActivityRetentionDays = 365;

    // Günlük özetler (ay)
    public const int MinDailySummaryRetentionMonths = 12;
    public const int MaxDailySummaryRetentionMonths = 60;
}