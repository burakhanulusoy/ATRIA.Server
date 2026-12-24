namespace ATRIA.Application.Features.Leaves.Results;

// İzin danışmanı: "Atria Asistan: karar vermeden önce" ve "Göndermeden önce bilmen gerekenler" kutuları.
// Metinleri backend yazar. Sadece bilgi verir: hiçbir talebi engellemez, karar vermez.
public record LeaveAdviceResult(
    IReadOnlyList<LeaveAdviceNote> Notes,    // Boşsa kutu gösterilmez
    LeaveAdviceTable? Table);                // Sadece yönetici adımında

public record LeaveAdviceNote(LeaveAdviceTone Tone, string Text);

public enum LeaveAdviceTone
{
    Good = 1,       // Yeşil tik: sorun yok
    Info = 2,
    Warning = 3     // Karardan önce bakılmalı
}

// Departmanın o günlerdeki tablosu
public record LeaveAdviceTable(
    IReadOnlyList<DateOnly> Days,            // Sadece iş günleri, en fazla 10
    bool HasMoreDays,                        // İzin 10 iş gününden uzunsa true: tablo ilk 10 günü gösterir
    IReadOnlyList<LeaveAdviceRow> People);   // En üstte talep sahibi, sonra izinliler

public record LeaveAdviceRow(
    Guid UserId,
    string FullName,
    bool IsRequester,
    bool IsMe,                               // "Zeynep (sen)"
    IReadOnlyList<LeaveAdviceDay> Days);     // Tablonun günleriyle aynı sırada

public enum LeaveAdviceDay
{
    Working = 1,
    Requested = 2,
    OnLeave = 3,
    HalfDay = 4
}