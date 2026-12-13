namespace ATRIA.Domain.Enums;

// Toplantı türü: kimin açabileceği, kimin görebileceği ve davetsiz birinin ne yapabileceği buna bağlı
public enum MeetingType
{
    Department = 1,   // Herkes açar; o kattakiler görür; davetsiz biri katılma isteği gönderir
    Company = 2,      // Müdür ve departman yöneticisi açar; bütün katlar görür; davetsiz biri katılma isteği gönderir
    Secret = 3        // Sadece müdür açar; sadece davetliler görür. Yapay zekâ, görev ve kayıtlı sohbet yok
}