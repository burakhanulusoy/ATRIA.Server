using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Companies.Results;

// Reactivated: abonelik yenilendiği için şirket askıdan çıktı mı? Status: şirketin şimdiki durumu.
public record SubscriptionUpdatedResult(bool Reactivated, CompanyStatus Status);