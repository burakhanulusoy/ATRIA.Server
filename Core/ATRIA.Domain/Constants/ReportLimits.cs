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

    // (YENİ) İşlem kayıtları (ay). Şirketsiz kayıtların (yanlış şirket koduyla giriş denemesi) süresi sabit.
    public const int DefaultAuditLogRetentionMonths = 24;
    public const int MinAuditLogRetentionMonths = 12;
    public const int MaxAuditLogRetentionMonths = 60;
    public const int UnownedAuditLogRetentionMonths = 24;


}