namespace ATRIA.Domain.Enums;

// Toplantı nasıl bitti (tutanakta ve görev dağıtımında fark eder)
public enum MeetingEndReason
{
    EndedByOwner = 1,   // Yönetici "Toplantıyı bitir" dedi
    AutoClosed = 2      // Herkes düştü, 5 dakika kimse dönmedi; LiveKit odayı kapattı
}