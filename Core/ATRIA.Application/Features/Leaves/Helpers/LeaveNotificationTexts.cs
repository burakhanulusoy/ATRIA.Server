using ATRIA.Application.Constants;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using System.Globalization;

namespace ATRIA.Application.Features.Leaves.Helpers;

// Zildeki izin bildirimlerinin metinleri (onaylı NotificationList tasarımı). İzin türü ve ret gerekçesi YAZILMAZ.
public static class LeaveNotificationTexts
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // ---------- TALEP SAHİBİNE ----------
    public static NotificationContent Forwarded(LeaveRequest leave)
    {
        return new("İzin talebini yöneticin onayladı", $"{Dates(leave)}. Şimdi İnsan Kaynakları'nın onayında.");
    }

    public static NotificationContent Approved(LeaveRequest leave)
    {
        return new("İznin onaylandı", $"{Dates(leave)}, {Days(leave.Days)}");
    }

    public static NotificationContent Rejected(LeaveRequest leave)
    {
        return new("İzin talebin reddedildi", $"{Dates(leave)}. Gerekçesini talebin içinde görebilirsin.");
    }

    public static NotificationContent Cancelled(LeaveRequest leave, string actorName)
    {
        return new("İznin iptal edildi", $"{Dates(leave)}. {actorName} iptal etti.");
    }

    public static NotificationContent Shortened(LeaveRequest leave)
    {
        return new("İznin kısaltıldı", $"Artık {AssistantDates.On(leave.EndDate)} bitiyor, {Days(leave.Days)}.");
    }

    public static NotificationContent EntitlementChanged(LeaveEntitlementChange change)
    {
        string start = change.EffectiveYear > LeaveRules.TodayInTurkey().Year ? $"{change.EffectiveYear} yılından itibaren" : "Artık";
        return new("Yıllık izin hakkın değişti", $"{start} {change.NewDays} gün. {change.ChangedByName} değiştirdi.");
    }

    public static NotificationContent BalanceAdjusted(LeaveBalanceAdjustment adjustment, decimal remainingDays)
    {
        string sign = adjustment.Days > 0 ? "+" : string.Empty;   // Eksi işaret sayının kendisinde zaten var
        return new("İzin bakiyen düzeltildi", $"{sign}{Days(adjustment.Days)}, kalan {Days(remainingDays)}. {adjustment.AdjustedByName} düzeltti.");
    }

    // ---------- ONAYLAYANA VE DEPARTMAN YÖNETİCİSİNE ----------

    // names: talep sahipleri, en uzun bekleyen önce
    public static NotificationContent ApprovalsWaiting(int count, IReadOnlyList<string> names)
    {
        if (count == 0)
        {
            return new("Bekleyen izin talebi kalmadı", "Bütün taleplere karar verildi.");
        }

        string people = names.Count switch
        {
            1 => names[0],
            2 => $"{names[0]} ve {names[1]}",
            _ => $"{names[0]}, {names[1]} ve {names.Count - 2} kişi daha"
        };

        return new($"{count} izin talebi onayını bekliyor", people);
    }

    public static NotificationContent ApprovedLeaveCancelled(LeaveRequest leave, string ownerName)
    {
        return new("Onayladığın izin iptal edildi", $"{ownerName}, {Dates(leave)}");
    }

    public static NotificationContent TeamLeaveApproved(LeaveRequest leave, string ownerName)
    {
        return new($"{TurkishSuffix.Genitive(ownerName)} izni kesinleşti", $"{Dates(leave)}, {Days(leave.Days)}");
    }

    // "14–18 Aralık", yarım günse "16 Aralık (sabah)"
    private static string Dates(LeaveRequest leave)
    {
        string range = AssistantDates.Range(leave.StartDate, leave.EndDate);
        return leave.HalfDay is null ? range : $"{range} ({DisplayNames.ForHalfDay(leave.HalfDay.Value).ToLower(Turkish)})";
    }

    private static string Days(decimal days)
    {
        return $"{days.ToString("0.#", Turkish)} gün";
    }
}