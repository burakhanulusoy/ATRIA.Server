namespace ATRIA.Application.Contracts.Infrastructure;

// SADECE GELİŞTİRME: test modunda bir modeli bilerek bozar, yedek modele geçişi denemek için (/api/dev/ai/run).
// Gerçek serviste kayıtlı değildir.
public interface IAiTestSwitch
{
    void Break(string model, AiFailureKind kind);
    void Repair(string model);
}