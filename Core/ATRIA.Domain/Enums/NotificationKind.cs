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
    TeamLeaveApproved = 12,         // Ekibinden birinin izni kesinleşti

    // ---------- Kişinin işi, hesabı ve toplantıları ----------
    DepartmentChanged = 20,
    TitleChanged = 21,
    BecameDepartmentManager = 22,
    PasswordChanged = 23,
    PhoneChanged = 24,
    PhoneChangeScheduled = 25,      // Müdürün numarasını İK değiştirdi, 24 saat sonra geçerli
    EmailChanged = 26,
    MeetingInvitationMissed = 27,

    // ---------- Departman yöneticisine ----------
    TeamMemberJoined = 30,
    TeamMemberLeft = 31,

    // ---------- Müdüre ve İnsan Kaynakları'na ----------
    AccountSecured = 40,            // Bir kişi hesabını güvenliğe aldı (İK ve müdür)
    SecurityAlert = 41,             // Kritik güvenlik olayı (müdür)
    SubscriptionEnding = 42,        // Müdür
    SupportReplied = 43,            // Talebi açan ve müdür

    // ---------- Uygulama sahibine ----------
    OwnerSupportTicket = 50,
    OwnerUrgentSupportTicket = 51,
    OwnerServiceDown = 52,
    OwnerServiceRecovered = 53,
    OwnerSecurityAlert = 54,
    OwnerAiProblem = 55,
    OwnerAiLimit = 56,
    OwnerSubscriptionEnding = 57    // Bir şirketin aboneliği bitecek
}