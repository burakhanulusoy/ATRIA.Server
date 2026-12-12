namespace ATRIA.Application.Features.Leaves.Results;

public record HolidayResult(Guid Id, DateOnly Date, string Name, bool IsHalfDay);

// "Türkiye tatillerini ekle" sonucu: kaç tanesi eklendi, kaçı zaten vardı
public record AddedHolidaysResult(int AddedCount, int SkippedCount, List<HolidayResult> Added);

// Ön hesap: seçilen tarihlerde kaç iş günü var ve aradaki tatiller (Angular bilgi olarak gösterir)
public record LeaveDaysResult(decimal Days, List<HolidayResult> Holidays);