namespace ATRIA.Domain.Enums;

public enum MessageKind
{
    User = 1,        // Bir kişinin mesajı
    Assistant = 2    // Atria Asistan'ın kanala gönderdiği özet (yapay zekâ modülünde). Göndereni yok.
}