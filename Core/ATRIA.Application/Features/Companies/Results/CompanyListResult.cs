using ATRIA.Application.Base;
using ATRIA.Application.Features.Companies.Helpers;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Companies.Results;

// GET /api/admin/companies: üstteki üç kart (süzgeçten bağımsız, bütün şirketler) + süzülmüş sayfa
public class CompanyListResult
{
    public CompanyListSummary Summary { get; set; } = new();
    public PagedResult<CompanyListItemResult> Companies { get; set; } = new();
}

// "7 şirket: 5 aktif, 1 deneme, 1 kurulumda" · "149 kullanıcı" · "Dikkat isteyen 3 şirket"
public class CompanyListSummary
{
    public int CompanyCount { get; set; }
    // Dördü toplanınca CompanyCount olur. Bitiyor ve ek süredekiler paketine göre Aktif ya da Deneme'de sayılır.
    public int ActiveCount { get; set; }      // Aktif, ücretli paket
    public int TrialCount { get; set; }       // Aktif, deneme paketi
    public int SetupCount { get; set; }
    public int SuspendedCount { get; set; }
    public int UserCount { get; set; }        // Bütün şirketlerde koltuk tutan kişi
    public int AttentionCount { get; set; }
}

public class CompanyListItemResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public int SeatCount { get; set; }
    public int UserLimit { get; set; }
    public SubscriptionPlan Plan { get; set; }
    public string PlanText { get; set; } = string.Empty;          // "Deneme", "Standart"
    public CompanyDisplayStatus DisplayStatus { get; set; }
    public string StatusText { get; set; } = string.Empty;        // "Deneme 5 günde bitiyor"
    public DateOnly SubscriptionEndDate { get; set; }
    public int DaysLeft { get; set; }                             // Bitişe kalan gün (geçtiyse eksi)
    public bool NeedsAttention { get; set; }
    public bool ManagerSecured { get; set; }                      // İşlemler menüsünde "Müdür hesabını aç" görünür


}