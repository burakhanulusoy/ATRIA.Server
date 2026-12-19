namespace ATRIA.Application.Features.Companies.Commands;

// Şirket kimliği alanları: "Yeni şirket kur" (O1) ve "Şirketi düzenle" (O2) aynı kurallarla doğrulanır
// (CompanyIdentityValidator). Kod bu alanlarda yok: kurulduktan sonra değişmez.
public interface ICompanyIdentity
{
    string Name { get; }
    string Sector { get; }
    string TaxOffice { get; }
    string TaxNumber { get; }
    string Phone { get; }
    string Email { get; }
    string Address { get; }
}