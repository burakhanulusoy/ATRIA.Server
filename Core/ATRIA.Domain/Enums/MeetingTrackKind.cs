namespace ATRIA.Domain.Enums;

// Toplantıda yöneticinin kapatabildiği yayınlar. Uzaktan AÇMA yok: kişi kendisi açar (gizlilik).
public enum MeetingTrackKind
{
    Microphone = 1,
    Camera = 2,
    ScreenShare = 3     // Ekran görüntüsü ve (varsa) ekranın sesi birlikte
}