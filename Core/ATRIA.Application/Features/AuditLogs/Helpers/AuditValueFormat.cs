using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// İşlem kaydındaki değerlerin okunur hali: "20 gün", "09:00", "14 Şubat 2024", "Pzt, Sal, Çar".
// Kayıt anındaki metin olarak saklanır; sonradan biçim değişse bile eski kayıt aynı okunur.
public static class AuditValueFormat
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Days(int value)
    {
        return $"{value} gün";
    }

    public static string Months(int value)
    {
        return $"{value} ay";
    }
    public static string Years(int value)
    {
        return $"{value} yıl";
    }

    public static string Minutes(int value)
    {
        return $"{value} dk";
    }

    public static string People(int value)
    {
        return $"{value} kişi";
    }

    public static string OnOff(bool value)
    {
        if (value)
        {
            return "Açık";
        }

        return "Kapalı";
    }
    public static string YesNo(bool value)
    {
        if (value)
        {
            return "Evet";
        }

        return "Hayır";
    }
    public static string? Time(TimeOnly? value)
    {
        return value?.ToString("HH:mm", Turkish);
    }

    public static string? Date(DateOnly? value)
    {
        return value?.ToString("d MMMM yyyy", Turkish);
    }
    // "1 Aralık 2026 – 31 Aralık 2026"
    public static string Period(DateOnly from, DateOnly to)
    {
        return $"{Date(from)} – {Date(to)}";
    }
    // Boş metin kayıtta "—" görünsün diye null olur (DisplayNames boş değer için "" döner)
    public static string? Text(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value;
    }

    // "Pzt, Sal, Çar, Per, Cum"
    public static string WorkDayList(WorkDays days)
    {
        var names = new List<string>();
        AddIfSet(names, days, WorkDays.Monday, "Pzt");
        AddIfSet(names, days, WorkDays.Tuesday, "Sal");
        AddIfSet(names, days, WorkDays.Wednesday, "Çar");
        AddIfSet(names, days, WorkDays.Thursday, "Per");
        AddIfSet(names, days, WorkDays.Friday, "Cum");
        AddIfSet(names, days, WorkDays.Saturday, "Cmt");
        AddIfSet(names, days, WorkDays.Sunday, "Paz");

        if (names.Count == 0)
        {
            return "Yok";
        }

        return string.Join(", ", names);
    }

    private static void AddIfSet(List<string> names, WorkDays days, WorkDays day, string name)
    {
        if (days.HasFlag(day))
        {
            names.Add(name);
        }
    }
}