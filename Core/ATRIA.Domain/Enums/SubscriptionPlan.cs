namespace ATRIA.Domain.Enums;

// Abonelik paketi. Ödeme şimdilik yok, kayıt baştan tutulur.
public enum SubscriptionPlan
{
    // Deneme, 30 gün.
    Trial = 1,

    // Başlangıç paketi.
    Starter = 2,

    // Standart paket.
    Standard = 3,

    // Kurumsal paket.
    Enterprise = 4
}