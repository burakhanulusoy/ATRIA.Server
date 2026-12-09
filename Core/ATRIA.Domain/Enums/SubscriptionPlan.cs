namespace ATRIA.Domain.Enums;

/// <summary>Abonelik paketi. Ödeme şimdilik yok, kayıt baştan tutulur.</summary>
public enum SubscriptionPlan
{
    /// <summary>Deneme, 30 gün.</summary>
    Trial = 1,

    /// <summary>Başlangıç paketi.</summary>
    Starter = 2,

    /// <summary>Standart paket.</summary>
    Standard = 3,

    /// <summary>Kurumsal paket.</summary>
    Enterprise = 4
}