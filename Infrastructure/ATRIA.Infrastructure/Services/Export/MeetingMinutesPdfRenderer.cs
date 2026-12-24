using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.MeetingSummaries.Results;
using ATRIA.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;


namespace ATRIA.Infrastructure.Services.Export;

// Toplantı tutanağının PDF'i (QuestPDF). İçerik panelle aynı: kişi panelde neyi görüyorsa PDF'te de onu görür.
// Yerleşim (A4 dikey): her sayfada üstte logo + şirket adı, altta oluşturulma zamanı ve sayfa numarası;
// içerikte başlık, toplantı bilgileri, yapay zekâ özeti (varsa), katılımcılar, görevler (ve yetkiye göre görev olayları).
// Yazı tipi: QuestPDF'in kendi Lato'su (Türkçe karakterleri destekler; sunucuda yazı tipi kurmak gerekmez).
// Lisans: Community (ServiceRegistration'da ayarlanır).
public class MeetingMinutesPdfRenderer : IMeetingMinutesPdfRenderer
{
    // Atria renkleri (Excel'le aynı)
    private const string Navy = "#3443C9";
    private const string Dark = "#101828";
    private const string Muted = "#667085";
    private const string Divider = "#E4E7EC";
    private const string Stripe = "#F6F7F9";
    private const string Warning = "#B54708";
    private const string Danger = "#B42318";
    private const string Success = "#067647";

    private const float LogoMaxWidth = 120;
    private const float LogoHeight = 36;
    private const float TaskMinSpace = 70;     // Görev bloğunun sayfaya sığması gereken en az yükseklik (başlık + 2 satır)

    public byte[] Render(MeetingMinutesDocument document)
    {
        MeetingMinutesResult minutes = document.Minutes;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontFamily(Fonts.Lato).FontSize(10).FontColor(Dark));

                page.Header().Element(header => ComposeHeader(header, document));
                page.Content().PaddingVertical(14).Element(content => ComposeContent(content, minutes));
                page.Footer().Element(footer => ComposeFooter(footer, document));
            });
        })
            .WithMetadata(new DocumentMetadata
            {
                Title = $"Toplantı tutanağı · {minutes.Title}",
                Author = document.CompanyName
            })
            .GeneratePdf();
    }

    // ---------- ÜST: LOGO + ŞİRKET ----------
    private static void ComposeHeader(IContainer container, MeetingMinutesDocument document)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                if (document.CompanyLogo is not null)
                {
                    row.ConstantItem(LogoMaxWidth).Height(LogoHeight).AlignLeft().AlignMiddle().Image(document.CompanyLogo).FitArea();
                }

                row.RelativeItem().AlignRight().AlignMiddle().Column(text =>
                {
                    text.Item().AlignRight().Text(document.CompanyName).SemiBold().FontSize(11);
                    text.Item().AlignRight().Text("Toplantı tutanağı").FontSize(9).FontColor(Muted);
                });
            });

            column.Item().PaddingTop(8).LineHorizontal(0.75f).LineColor(Navy);
        });
    }

    // ---------- ALT: OLUŞTURULMA + SAYFA ----------
    private static void ComposeFooter(IContainer container, MeetingMinutesDocument document)
    {
        container.Row(row =>
        {
            row.RelativeItem().Text($"Oluşturulma: {document.GeneratedAt:dd.MM.yyyy HH:mm} · Atria").FontSize(8).FontColor(Muted);

            row.RelativeItem().AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                text.Span("Sayfa ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });
    }

    // ---------- İÇERİK ----------
    private static void ComposeContent(IContainer container, MeetingMinutesResult minutes)
    {
        container.Column(column =>
        {
            column.Spacing(16);

            column.Item().Text(minutes.Title).FontSize(18).Bold();
            column.Item().Element(info => ComposeInfo(info, minutes));

            if (minutes.Summary is not null)
            {
                column.Item().Element(summary => ComposeSummary(summary, minutes.Summary));
            }

            column.Item().Element(participants => ComposeParticipants(participants, minutes.Participants));
            column.Item().Element(tasks => ComposeTasks(tasks, minutes));
        });
    }

    // Toplantı bilgileri: iki sütunlu "etiket: değer" listesi
    private static void ComposeInfo(IContainer container, MeetingMinutesResult minutes)
    {
        DateTime startedAt = AppTimeZone.ToTurkeyTime(minutes.StartedAt);
        string time = $"{startedAt:HH:mm}";
        if (minutes.EndedAt is not null)
        {
            time += $" - {AppTimeZone.ToTurkeyTime(minutes.EndedAt.Value):HH:mm}";
        }

        var items = new List<(string Label, string Value)>
        {
            ("Tür", DisplayNames.ForMeetingType(minutes.Type)),
            ("Tarih", $"{startedAt:dd.MM.yyyy}"),
            ("Saat", time),
            ("Süre", $"{minutes.DurationMinutes} dakika"),
            ("Açan", minutes.CreatedByName),
            ("Yönetici", minutes.OwnerName),
            ("Nasıl bitti", DisplayNames.ForMeetingEndReason(minutes.EndReason))
        };

        if (minutes.DepartmentName is not null)
        {
            items.Insert(1, ("Departman", minutes.DepartmentName));
        }

        container.Background(Stripe).Padding(10).Column(column =>
        {
            column.Spacing(4);

            // İki sütun: sol yarı ve sağ yarı
            int half = (items.Count + 1) / 2;
            for (int i = 0; i < half; i++)
            {
                (string Label, string Value) left = items[i];
                (string Label, string Value)? right = i + half < items.Count ? items[i + half] : null;

                column.Item().Row(row =>
                {
                    ComposeInfoCell(row.RelativeItem(), left.Label, left.Value);
                    if (right is not null)
                    {
                        ComposeInfoCell(row.RelativeItem(), right.Value.Label, right.Value.Value);
                    }
                    else
                    {
                        row.RelativeItem();
                    }
                });
            }
        });
    }

    private static void ComposeInfoCell(IContainer container, string label, string value)
    {
        container.Text(text =>
        {
            text.Span($"{label}: ").FontColor(Muted);
            text.Span(value).SemiBold();
        });
    }

    // ---------- ÖZET ----------
    private static void ComposeSummary(IContainer container, MeetingSummaryResult summary)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(title => ComposeSectionTitle(title, "Toplantı özeti"));

            if (summary.Overview is null || summary.ReadyAt is null)
            {
                column.Item().Text(summary.StatusText).FontColor(Muted);
                return;
            }

            string source = summary.EditedAt is null
     ? $"Atria Asistan hazırladı, {AppTimeZone.ToTurkeyTime(summary.ReadyAt.Value):dd.MM.yyyy HH:mm}"
     : $"{summary.EditedByName} düzeltti, {AppTimeZone.ToTurkeyTime(summary.EditedAt.Value):dd.MM.yyyy HH:mm}";
            column.Item().Text(source).FontSize(8).FontColor(Muted);


            column.Item().Text(summary.Overview).LineHeight(1.4f);
            ComposeSummaryList(column, "Alınan kararlar", summary.Decisions);
            ComposeSummaryList(column, "Konuşulan konular", summary.Topics);
            ComposeSummaryList(column, "Açık kalan konular", summary.OpenIssues);

            foreach (string warning in summary.Warnings)
            {
                column.Item().Text(warning).FontSize(8).Italic().FontColor(Warning);
            }
        });
    }

    private static void ComposeSummaryList(ColumnDescriptor column, string title, IReadOnlyList<string> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        column.Item().PaddingTop(4).Text(title).SemiBold();
        foreach (string item in items)
        {
            column.Item().Row(row =>
            {
                row.ConstantItem(12).Text("•").FontColor(Navy);
                row.RelativeItem().Text(item);
            });
        }
    }

    // ---------- KATILIMCILAR ----------
    private static void ComposeParticipants(IContainer container, List<MeetingMinutesParticipantResult> participants)
    {
        container.Column(column =>
        {
            column.Item().Element(title => ComposeSectionTitle(title, $"Katılımcılar ({participants.Count})"));

            // Başlık satırı
            column.Item().BorderBottom(0.75f).BorderColor(Divider).PaddingBottom(4).Row(row =>
            {
                row.RelativeItem(3).Text("Ad Soyad").FontSize(9).FontColor(Muted);
                row.RelativeItem(3).Text("Ünvan").FontSize(9).FontColor(Muted);
                row.RelativeItem(3).Text("Durum").FontSize(9).FontColor(Muted);
                row.ConstantItem(55).AlignRight().Text("İlk giriş").FontSize(9).FontColor(Muted);
                row.ConstantItem(50).AlignRight().Text("Süre").FontSize(9).FontColor(Muted);
            });

            foreach (MeetingMinutesParticipantResult participant in participants)
            {
                bool attended = participant.Attendance != MeetingAttendance.Absent;

                column.Item().BorderBottom(0.5f).BorderColor(Divider).PaddingVertical(4).Row(row =>
                {
                    row.RelativeItem(3).Text(participant.FullName).SemiBold();
                    row.RelativeItem(3).Text(participant.Title).FontColor(Muted);

                    string attendanceColor = participant.Attendance == MeetingAttendance.Attended ? Dark : Warning;
                    row.RelativeItem(3).Text(DisplayNames.ForAttendance(participant.Attendance)).FontColor(attendanceColor);

                    string firstJoined = participant.FirstJoinedAt is not null
                        ? $"{AppTimeZone.ToTurkeyTime(participant.FirstJoinedAt.Value):HH:mm}"
                        : "-";
                    row.ConstantItem(55).AlignRight().Text(firstJoined);
                    row.ConstantItem(50).AlignRight().Text(attended ? $"{participant.ConnectedMinutes} dk" : "-");
                });
            }
        });
    }

    // ---------- GÖREVLER ----------
    private static void ComposeTasks(IContainer container, MeetingMinutesResult minutes)
    {
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Element(title => ComposeSectionTitle(title, $"Görevler ({minutes.Tasks.Count})"));

            if (minutes.Tasks.Count == 0)
            {
                column.Item().Text("Bu toplantıda görev verilmedi.").FontColor(Muted);
                return;
            }

            // Kişi sadece kendi görevlerinin olaylarını görüyorsa bunu belirt (eksik sanılmasın)
            if (!minutes.ShowsAllTaskEvents)
            {
                column.Item().Text("Görev geçmişinden sadece size ait görevlerin olayları gösterilir.").FontSize(8).Italic().FontColor(Muted);
            }

            foreach (MeetingMinutesTaskResult task in minutes.Tasks)
            {
                // Sayfanın dibinde başlığı yalnız kalmasın: en az bu kadar yer yoksa görev sonraki sayfadan başlar.
                // (ShowEntire değil: olayları çok olan görev bir sayfaya sığmazsa PDF hata verirdi)
                column.Item().EnsureSpace(TaskMinSpace).Border(0.5f).BorderColor(Divider).Padding(8).Element(block => ComposeTask(block, task));
            }
        });
    }

    private static void ComposeTask(IContainer container, MeetingMinutesTaskResult task)
    {
        container.Column(column =>
        {
            column.Spacing(3);

            column.Item().Row(row =>
            {
                row.RelativeItem().Text(task.Title).SemiBold().FontSize(11);
                row.AutoItem().PaddingLeft(8).Text(DisplayNames.ForMeetingTaskOutcome(task.State, task.Status, task.IsOverdue))
                    .SemiBold().FontColor(OutcomeColor(task));
            });

            column.Item().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(9).FontColor(Muted));
                text.Span("Kimde: ");
                text.Span(task.AssigneeName).FontColor(Dark);
                text.Span($" · Bitiş: {task.DueDate:dd.MM.yyyy}");

                if (task.CompletedAt is not null)
                {
                    text.Span($" · Yaptım dediği gün: {AppTimeZone.ToTurkeyTime(task.CompletedAt.Value):dd.MM.yyyy}");
                    if (task.CompletedLate)
                    {
                        text.Span(" (geç yapıldı)").FontColor(Warning).SemiBold();
                    }
                }
            });

            if (!string.IsNullOrWhiteSpace(task.Note))
            {
                column.Item().Text(task.Note).FontSize(9).Italic();
            }

            if (task.Events.Count > 0)
            {
                column.Item().PaddingTop(4).BorderTop(0.5f).BorderColor(Divider).PaddingTop(4).Column(events =>
                {
                    events.Spacing(2);
                    foreach (MeetingMinutesEventResult item in task.Events)
                    {
                        events.Item().Row(row =>
                        {
                            row.ConstantItem(80).Text($"{AppTimeZone.ToTurkeyTime(item.OccurredAt):dd.MM.yyyy HH:mm}").FontSize(8).FontColor(Muted);
                            row.RelativeItem().Text(text =>
                            {
                                text.DefaultTextStyle(style => style.FontSize(8));
                                text.Span(item.ActorName).SemiBold();
                                text.Span($" {DisplayNames.ForWorkTaskAction(item.Action)}");
                                if (!string.IsNullOrWhiteSpace(item.Note))
                                {
                                    text.Span($": {item.Note}").FontColor(Muted);
                                }
                            });
                        });
                    }
                });
            }
        });
    }

    // Durumun rengi: gecikti kırmızı, yapıldı yeşil, kaldırılan/iptal gri, onay bekleyen turuncu
    private static string OutcomeColor(MeetingMinutesTaskResult task)
    {
        if (task.Status is null)
        {
            return Muted;
        }

        if (task.IsOverdue)
        {
            return Danger;
        }

        switch (task.Status.Value)
        {
            case WorkTaskStatus.Done: return Success;
            case WorkTaskStatus.AwaitingApproval: return Warning;
            default: return Dark;
        }
    }

    private static void ComposeSectionTitle(IContainer container, string title)
    {
        container.PaddingBottom(4).Text(title).FontSize(13).Bold().FontColor(Navy);
    }
}