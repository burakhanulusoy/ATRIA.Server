namespace ATRIA.Domain.Enums;

// Tutanaktaki katılımcılar bölümü: kişi toplantıya ne oldu (toplantı bittikten sonra hesaplanır, tabloda tutulmaz)
public enum MeetingAttendance
{
    Attended = 1,   // Odaya en az bir kez girdi
    Removed = 2,    // Girdi, yönetici toplantıdan çıkardı
    Absent = 3      // Davet edildi, hiç girmedi (daveti reddeden de burada)
}