namespace ATRIA.Application.Features.People.Helpers;

// Cep telefonu kurallarının mesajları. Taslak, Bilgileri düzenle ve hesap açma aynı metni döner;
// Angular hatayı PhoneNumber alanının altında gösterir.
public static class PhoneNumberMessages
{
    // İlk girişi bekleyen ve aktif hesapta telefon boş bırakılamaz (taslakta isteğe bağlı)
    public const string Required = "Cep telefonu zorunludur.";

    // Numara şirkette başka bir hesapta (taslaklar dahil, kapatılmış hesaplar hariç)
    public const string Taken = "Bu telefon numarası başka bir hesapta kayıtlı.";
}