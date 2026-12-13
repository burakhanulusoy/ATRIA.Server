namespace ATRIA.Domain.Enums;

// Görevin türü
public enum WorkTaskKind
{
    Personal = 1,   // Kişisel: kişi kendisi ekler; onay yok, sadece kendisi görür
    Meeting = 2     // Toplantı: toplantı sahibi verir; "Yaptım" sonrası departman yöneticisi onaylar (Toplantılar modülü)
}