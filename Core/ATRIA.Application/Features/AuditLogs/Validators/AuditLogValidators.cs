using ATRIA.Application.Constants;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.AuditLogs.Validators;

// İşlem kaydı uçlarının ortak dönem kuralları (liste, özet, güvenlik, Excel). Boş tarihler önce doldurulur (AuditLogPeriod.Resolve).
public abstract class AuditLogPeriodValidator<T> : AbstractValidator<T> where T : IAuditLogPeriod
{
    protected AuditLogPeriodValidator()
    {
        RuleFor(x => x)
            .Must(HaveOrderedDates)
            .WithMessage("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        RuleFor(x => x)
            .Must(StayWithinMaxRange)
            .WithMessage($"Tarih aralığı en fazla {AuditLogPeriod.MaxMonths} ay olabilir.");
    }

    private static bool HaveOrderedDates(T query)
    {
        var (from, to) = AuditLogPeriod.Resolve(query.From, query.To, AppTimeZone.TodayInTurkey());
        return from <= to;
    }

    // Sıra hatası ayrı kuralda: burada sadece aralığın genişliğine bakılır
    private static bool StayWithinMaxRange(T query)
    {
        var (from, to) = AuditLogPeriod.Resolve(query.From, query.To, AppTimeZone.TodayInTurkey());
        return from > to || AuditLogPeriod.IsWithinMaxRange(from, to);
    }
}

// Liste ve Excel'in (4c) süzgeç kuralları: dönem + kategori, önem, işlemi yapan türü, IP ve arama
public abstract class AuditLogFilterValidator<T> : AuditLogPeriodValidator<T> where T : IAuditLogFilter
{
    public const int SearchMaxLength = 100;

    protected AuditLogFilterValidator()
    {
        RuleFor(x => x.Category)
            .IsInEnum().When(x => x.Category.HasValue).WithMessage("Kategori geçersiz.");

        RuleFor(x => x.Severity)
            .IsInEnum().When(x => x.Severity.HasValue).WithMessage("Önem geçersiz.");

        RuleFor(x => x.ActorKind)
            .IsInEnum().When(x => x.ActorKind.HasValue).WithMessage("İşlemi yapan türü geçersiz.");

        RuleFor(x => x.Ip)
            .Must(AuditLogFilterBuilder.IsValidIp).WithMessage("IP adresi geçersiz.");

        RuleFor(x => x.Search)
            .MaximumLength(SearchMaxLength).WithMessage($"Arama en fazla {SearchMaxLength} karakter olabilir.");
    }
}

public class GetAuditLogsValidator : AuditLogFilterValidator<GetAuditLogsQuery>
{
    public GetAuditLogsValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).When(x => x.Page.HasValue).WithMessage("Sayfa numarası 1 ya da daha büyük olmalı.");
    }
}

public class ExportAuditLogsValidator : AuditLogFilterValidator<ExportAuditLogsQuery>
{
}

public class GetAuditLogSummaryValidator : AuditLogPeriodValidator<GetAuditLogSummaryQuery>
{
}

public class GetAuditLogSecurityValidator : AuditLogPeriodValidator<GetAuditLogSecurityQuery>
{
}