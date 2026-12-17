using ATRIA.Domain.Entities;
using System.Globalization;

namespace ATRIA.Application.Features.AuditLogs.Helpers;

// Handler'da "önce / sonra" listesini kurar. Değişmeyen alan listeye girmez; hiçbir şey değişmediyse kayıt da yazılmaz.
// Kullanım:
//   var changes = new AuditChangeList();
//   changes.Track("Ünvan", person.Title, request.Title);
//   changes.TrackHidden("Telefon", person.Phone, request.Phone);   // KVKK: değer yazılmaz
//   if (changes.HasChanges) { ... Summary = changes.BuildSummary(), Changes = changes.Items ... }
public class AuditChangeList
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly List<AuditLogChange> changes = [];

    public IReadOnlyList<AuditLogChange> Items
    {
        get { return changes; }
    }

    public bool HasChanges
    {
        get { return changes.Count > 0; }
    }

    // Değerleri olduğu gibi yazar. Değerler kayıt anındaki okunur metin olmalı ("20 gün", "Yazılım").
    public void Track(string field, string? before, string? after)
    {
        if (before == after)
        {
            return;
        }

        changes.Add(new AuditLogChange { Field = field, Before = before, After = after });
    }

    // KVKK: sadece alanın değiştiği yazılır, değerler yazılmaz (T.C. no, adres, telefon, e-posta, doğum tarihi...).
    public void TrackHidden(string field, string? before, string? after)
    {
        if (before == after)
        {
            return;
        }

        changes.Add(new AuditLogChange { Field = field, IsHidden = true });
    }

    // Tablodaki ikinci satır.
    //   Tek değişiklik: "Uzakta sayılma süresi 15 dk → 20 dk" (gizliyse "Telefon değişti")
    //   Birden fazla:   "Ünvan, yıllık izin hakkı"
    public string BuildSummary()
    {
        if (changes.Count == 0)
        {
            return string.Empty;
        }

        if (changes.Count == 1)
        {
            AuditLogChange only = changes[0];
            if (only.IsHidden)
            {
                return $"{only.Field} değişti";
            }

            return $"{only.Field} {only.Before ?? "—"} → {only.After ?? "—"}";
        }

        // İlk alan olduğu gibi, sonrakiler küçük harfle başlar (Türkçe kurala göre: "İzin" → "izin")
        var names = new List<string> { changes[0].Field };
        foreach (AuditLogChange change in changes.Skip(1))
        {
            names.Add(LowerFirst(change.Field));
        }

        return string.Join(", ", names);
    }

    private static string LowerFirst(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        return char.ToLower(text[0], Turkish) + text[1..];
    }
}