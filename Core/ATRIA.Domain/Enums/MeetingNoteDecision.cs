namespace ATRIA.Domain.Enums;

// Kişinin "Konuşman notlara girsin mi?" sorusuna cevabı
public enum MeetingNoteDecision
{
    Accepted = 1,
    Declined = 2,     // Baştan istemedi. Toplantı bitince SİLİNİR: "kabul etmeyenler" listesi tutulmaz.
    Withdrawn = 3     // Kabul etmişti, sonradan vazgeçti
}