namespace ATRIA.Domain.Enums;

// Acil durumda aranacak kişinin yakınlığı (tasarımdaki seçenekler).
public enum EmergencyContactRelation
{
    Mother = 1,    // Annesi
    Father = 2,    // Babası
    Spouse = 3,    // Eşi
    Sibling = 4,   // Kardeşi
    Other = 5      // Diğer
}