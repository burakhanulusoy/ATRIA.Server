namespace ATRIA.Application.Contracts.Realtime;

// Sunucunun UYGULAMA SAHİBİNİN tarayıcısında çağırdığı metotlar (OwnerHub, /hubs/owner).
// AppHub'dan ayrı: o bağlantı şirkete bağlıdır (ofis, sohbet), uygulama sahibinin ise şirketi yoktur.
public interface IOwnerClient
{
    // Bir destek talebi açıldı ya da değişti. Angular listeyi, açıksa talebi ve menüdeki sayıyı API'den yeniden ister.
    Task SupportTicketChanged(SupportTicketChangedMessage message);


    // Zil değişti: yeni bildirim ya da yeni sayı (AppHub'daki ile aynı)
    Task NotificationsChanged(NotificationsChangedMessage message);
}