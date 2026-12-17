namespace ATRIA.Domain.Enums;

// İşlemi kim yaptı?
public enum AuditActorKind
{
    User = 1,       // Giriş yapmış bir kişi
    System = 2,     // Atria'nın kendisi: gece işleri, otomatik kilitleme ("Atria (otomatik)")
    Anonymous = 3   // Oturum açmamış biri: başarısız giriş denemesi
}