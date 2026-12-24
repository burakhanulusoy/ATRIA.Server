namespace ATRIA.Application.Contracts.Persistence.Models;

// Sabah özetinin gidebileceği kişi (aktif hesap)
public record MorningRecipientRow(
    Guid UserId,
    string FirstName,
    string LastName,
    Guid? DepartmentId,
    bool IsManager,
    bool IsHumanResources)
{
    public string FullName
    {
        get { return $"{FirstName} {LastName}"; }
    }
}

public enum ExpiringDocumentKind
{
    HealthReport = 1,
    FixedTermContract = 2
}

// ExpiresOn: geçerli olduğu son gün
public record ExpiringDocumentRow(string FullName, ExpiringDocumentKind Kind, DateOnly ExpiresOn);