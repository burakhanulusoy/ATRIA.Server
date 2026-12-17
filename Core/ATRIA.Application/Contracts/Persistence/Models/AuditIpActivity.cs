namespace ATRIA.Application.Contracts.Persistence.Models;

// Bir IP adresinin belli bir süredeki kayıtları (yoğun giriş denemesi tespiti için).
// EventCount: kayıt sayısı. TargetCount: bu kayıtlarda geçen farklı hesap sayısı (bilinmeyen kullanıcılar sayılmaz).
public record AuditIpActivity(int EventCount, int TargetCount);