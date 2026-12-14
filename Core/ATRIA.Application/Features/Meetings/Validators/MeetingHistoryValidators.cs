using ATRIA.Application.Constants;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Queries;
using FluentValidation;

namespace ATRIA.Application.Features.Meetings.Validators;

// Geçmiş listesi ve Excel'in ortak filtre kuralları. Boş tarihler önce doldurulur (MeetingHistoryDates.Resolve),
// kurallar handler'ın kullanacağı tarihlere uygulanır.
public abstract class MeetingHistoryFilterValidator<T> : AbstractValidator<T> where T : IMeetingHistoryQuery
{
    public const int SearchMaxLength = 100;

    protected MeetingHistoryFilterValidator()
    {
        RuleFor(x => x.Type)
            .IsInEnum().When(x => x.Type.HasValue).WithMessage("Toplantı türü geçersiz.");

        RuleFor(x => x.Search)
            .MaximumLength(SearchMaxLength).WithMessage($"Arama en fazla {SearchMaxLength} karakter olabilir.");

        RuleFor(x => x)
            .Must(HaveOrderedDates)
            .WithMessage("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        RuleFor(x => x)
            .Must(StayWithinMaxRange)
            .WithMessage($"Tarih aralığı en fazla {MeetingHistoryDates.MaxMonths} ay olabilir.");
    }

    private static bool HaveOrderedDates(T query)
    {
        var (from, to) = MeetingHistoryDates.Resolve(query.From, query.To, AppTimeZone.TodayInTurkey());
        return from <= to;
    }

    // Sıra hatası ayrı kuralda: burada sadece aralığın genişliğine bakılır
    private static bool StayWithinMaxRange(T query)
    {
        var (from, to) = MeetingHistoryDates.Resolve(query.From, query.To, AppTimeZone.TodayInTurkey());
        return from > to || MeetingHistoryDates.IsWithinMaxRange(from, to);
    }
}

public class GetMeetingHistoryValidator : MeetingHistoryFilterValidator<GetMeetingHistoryQuery>
{
    public GetMeetingHistoryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).When(x => x.Page.HasValue).WithMessage("Sayfa numarası 1 ya da daha büyük olmalı.");
    }
}

public class ExportMeetingHistoryValidator : MeetingHistoryFilterValidator<ExportMeetingHistoryQuery>
{
}