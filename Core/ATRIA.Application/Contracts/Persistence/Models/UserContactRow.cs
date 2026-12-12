namespace ATRIA.Application.Contracts.Persistence.Models;

// Bildirim göndermek için gereken en az bilgi: kim, adı ne, e-postası ne (KVKK: fazlası yok)
public record UserContactRow(Guid Id, string FullName, string Email);