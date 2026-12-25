namespace ATRIA.Domain.Enums;

// Zildeki bildirimin türü. Angular simgeyi, rengi ve basınca açılacak ekranı buna göre seçer (NotificationList tasarımı).
public enum NotificationKind
{
    // ---------- Kişinin kendi izni ----------
    LeaveForwarded = 1,             // Yöneticisi onayladı, İK bekleniyor
    LeaveApproved = 2,
    LeaveRejected = 3,
    LeaveCancelled = 4,             // İK başlamış izni iptal etti
    LeaveShortened = 5,
    LeaveEntitlementChanged = 6,    // Yıllık izin hakkı değişti
    LeaveBalanceAdjusted = 7,

    // ---------- Onaylayana ve departman yöneticisine ----------
    LeaveApprovalsWaiting = 10,     // Kişi başına TEK satır: "3 izin talebi onayını bekliyor"
    ApprovedLeaveCancelled = 11,    // Onayladığı izni sahibi iptal etti
    TeamLeaveApproved = 12          // Ekibinden birinin izni kesinleşti
}