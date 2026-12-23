namespace ATRIA.Application.Contracts.Infrastructure;

// Yapay zekâ masraflarının Excel'i, iki sayfa: "Şirketler" ve "Günlük". Dosya biçimi Infrastructure'ın işi (ClosedXML).
public interface IAiCostExcelExporter
{
    byte[] Export(AiCostExcelReport report);
}

// MonthText: "Aralık 2026". GeneratedAt: Türkiye saati. Tutarlar dolar.
public record AiCostExcelReport(
    string MonthText,
    DateTime GeneratedAt,
    decimal TotalUsd,
    IReadOnlyList<AiCompanyCostExcelRow> Companies,
    IReadOnlyList<AiDailyCostExcelRow> Days);

public record AiCompanyCostExcelRow(
    string CompanyName,
    string CompanyCode,
    string PlanText,
    string StatusText,
    decimal SpentUsd,
    decimal PreviousUsd,
    int RequestCount,
    decimal LimitUsd,
    int PercentUsed);

public record AiDailyCostExcelRow(
    DateOnly Day,
    string CompanyName,
    string JobName,
    string Model,
    string ApiKeyName,
    int RequestCount,
    decimal CostUsd);