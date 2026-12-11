namespace ATRIA.Domain.Enums;

// Sözleşme türü. Özette: "BELİRSİZ SÜRELİ, tam zamanlı"
public enum ContractType
{
    Indefinite = 1,   // Belirsiz süreli
    FixedTerm = 2     // Belirli süreli: bitiş tarihi zorunlu, bitmeden önce İK'ya hatırlatma gider
}