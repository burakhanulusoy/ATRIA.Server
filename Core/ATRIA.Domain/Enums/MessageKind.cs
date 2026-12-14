namespace ATRIA.Domain.Enums;

public enum MessageKind
{
    User = 1,        // Bir kişinin mesajı
    Assistant = 2,   // Atria Asistan'ın kanala gönderdiği özet (yapay zekâ modülünde). Göndereni yok.
    Call = 3         // Özel sohbette birebir aramanın notu. Göndereni ARAYAN (not onun tarafında durur, okunmamış
                     // sayısına sadece arananda girer); metni yok, ayrıntı Call kaydında. Düzenlenemez, silinemez.
}