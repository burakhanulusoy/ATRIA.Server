using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Domain.Enums;
using ClosedXML.Excel;
using ClosedXML.Excel.Drawings;

namespace ATRIA.Infrastructure.Services.Export;

// Kişiler listesinin kurumsal biçimli Excel dosyası.
// Yerleşim: 1-2. satır logo + başlık + oluşturulma/filtre bilgisi, 3. satır boş, 4. satır sütun başlıkları, 5+ veriler.
public class PeopleExcelExporter : IPeopleExcelExporter
{
    // Atria renkleri
    private static readonly XLColor Navy = XLColor.FromHtml("#3443C9");
    private static readonly XLColor Dark = XLColor.FromHtml("#101828");
    private static readonly XLColor Muted = XLColor.FromHtml("#667085");
    private static readonly XLColor RowStripe = XLColor.FromHtml("#F6F7F9");
    private static readonly XLColor Divider = XLColor.FromHtml("#E4E7EC");
    private static readonly XLColor Warning = XLColor.FromHtml("#B54708");    // Turuncu: yaklaşan bitiş, eksik belge
    private static readonly XLColor Danger = XLColor.FromHtml("#B42318");     // Kırmızı: süresi dolmuş

    private const int HeaderRow = 4;
    private const int ExpiryWarningDays = 30;

    // Logo ölçüleri (piksel). Oran korunur: önce yüksekliğe sığdırılır, çok genişse genişliğe.
    private const int LogoMaxHeight = 44;
    private const int LogoMaxWidth = 160;
    private const int LogoTopOffset = 7;        // 1. satırın üstünden boşluk
    private const int LogoTextGap = 12;         // Logo ile şirket adı arasındaki boşluk
    private const double IndentPixels = 9.0;    // Excel'de bir girinti (indent) adımı yaklaşık 9 piksel

    // Sütunlar: başlık + genişlik (karakter). Sabit genişlik: dosya her bilgisayarda aynı görünür.
    private static readonly (string Title, double Width)[] Columns =
    [
        ("Ad Soyad", 24),
        ("E-posta", 32),
        ("Cep telefonu", 18),
        ("Ünvan", 26),
        ("Departman", 16),
        ("Rol", 22),
        ("Hesap", 20),
        ("İşe başlama", 13),
        ("Çalışma şekli", 14),
        ("Sözleşme", 16),
        ("Sözleşme bitişi", 15),
        ("Yıllık izin (gün)", 12),
        ("Zorunlu belgeler", 13),
        ("Sağlık raporu bitişi", 15),
        ("Son giriş", 18)
    ];

    public byte[] Export(PeopleExcelReport report)
    {
        using var workbook = new XLWorkbook();
        workbook.Properties.Author = "Atria";
        workbook.Properties.Title = $"{report.CompanyName} · Kişiler";

        IXLWorksheet sheet = workbook.Worksheets.Add("Kişiler");
        sheet.Style.Font.FontName = "Calibri";
        sheet.Style.Font.FontSize = 11;

        WriteTitle(sheet, report);
        WriteHeader(sheet);
        int lastRow = WriteRows(sheet, report.Rows);
        WriteTotal(sheet, lastRow + 2, report.Rows.Count);
        ConfigureSheet(sheet, lastRow);

        // Dosyayı bellekte oluştur. MemoryStream disk/ağ kullanmaz; senkron SaveAs burada sorun değil.
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    // ---------- 1-2. SATIR: LOGO + BAŞLIK (DEĞİŞTİ) ----------
    // Logo varsa sol üste konur; şirket adı ve alt satır, girinti (indent) ile logonun sağından başlar.
    // Neden girinti? Excel'de resimler hücrelerin ÜSTÜNDE yüzer; yazıyı resmin yanına itmenin yolu girinti.
    private static void WriteTitle(IXLWorksheet sheet, PeopleExcelReport report)
    {
        int indent = 0;
        if (report.CompanyLogo is not null)
        {
            int logoWidth = AddLogo(sheet, report.CompanyLogo);
            indent = (int)Math.Ceiling((logoWidth + LogoTextGap) / IndentPixels);
        }

        IXLCell title = sheet.Cell(1, 1);
        title.Value = $"{report.CompanyName} · Kişiler";
        title.Style.Font.Bold = true;
        title.Style.Font.FontSize = 16;
        title.Style.Font.FontColor = Dark;
        title.Style.Alignment.Indent = indent;
        title.Style.Alignment.Vertical = XLAlignmentVerticalValues.Bottom;   // Adı alt satıra yakın: ikisi logonun ortasında toplanır

        IXLCell subtitle = sheet.Cell(2, 1);
        subtitle.Value = $"Oluşturulma: {report.GeneratedAt:dd.MM.yyyy HH:mm} · {report.FilterDescription}";
        subtitle.Style.Font.FontSize = 10;
        subtitle.Style.Font.FontColor = Muted;
        subtitle.Style.Alignment.Indent = indent;
        subtitle.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        // İki satırın toplam yüksekliği (~59 piksel) logoyu üstten ve alttan boşlukla sarar
        sheet.Row(1).Height = 26;
        sheet.Row(2).Height = 18;
    }

    // Logoyu sol üste yerleştirir, ekrandaki genişliğini (piksel) döndürür.
    private static int AddLogo(IXLWorksheet sheet, byte[] logo)
    {
        // ClosedXML resmi kaydederken bu akıştan okur; MemoryStream bellekte durduğu için kapatmak gerekmez
        var stream = new MemoryStream(logo);
        IXLPicture picture = sheet.AddPicture(stream);

        // Oranı koruyarak küçült: önce yüksekliğe göre, sonuç çok genişse genişliğe göre
        double scale = LogoMaxHeight / (double)picture.OriginalHeight;
        if (picture.OriginalWidth * scale > LogoMaxWidth)
        {
            scale = LogoMaxWidth / (double)picture.OriginalWidth;
        }

        int width = (int)Math.Round(picture.OriginalWidth * scale);
        int height = (int)Math.Round(picture.OriginalHeight * scale);

        // A1 hücresinin sol üst köşesine, üstten biraz boşlukla
        picture.MoveTo(sheet.Cell(1, 1), 0, LogoTopOffset).WithSize(width, height);
        return width;
    }

    // ---------- 4. SATIR: SÜTUN BAŞLIKLARI ----------
    private static void WriteHeader(IXLWorksheet sheet)
    {
        for (int i = 0; i < Columns.Length; i++)
        {
            sheet.Cell(HeaderRow, i + 1).Value = Columns[i].Title;
            sheet.Column(i + 1).Width = Columns[i].Width;
        }

        IXLRange header = sheet.Range(HeaderRow, 1, HeaderRow, Columns.Length);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = Navy;
        header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        header.Style.Alignment.WrapText = true;    // "Sağlık raporu bitişi" iki satıra sığsın

        sheet.Row(HeaderRow).Height = 32;
    }

    // ---------- 5+. SATIRLAR: VERİLER ----------
    // Dönüş: son veri satırının numarası
    private static int WriteRows(IXLWorksheet sheet, IReadOnlyList<PersonExportRow> rows)
    {
        DateOnly today = DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(DateTime.UtcNow));
        int requiredCount = Domain.Constants.DocumentTypeRules.RequiredTypes.Count();
        int row = HeaderRow + 1;

        foreach (PersonExportRow person in rows)
        {
            sheet.Cell(row, 1).Value = $"{person.FirstName} {person.LastName}";
            sheet.Cell(row, 2).Value = person.Email ?? string.Empty;
            sheet.Cell(row, 3).Value = FormatPhone(person.PhoneNumber);
            sheet.Cell(row, 4).Value = person.Title;
            sheet.Cell(row, 5).Value = person.DepartmentName ?? string.Empty;
            sheet.Cell(row, 6).Value = DisplayNames.ForRole(person.Role);
            sheet.Cell(row, 7).Value = DisplayNames.ForAccountStatus(person.Status);
            SetDate(sheet.Cell(row, 8), person.StartDate);
            sheet.Cell(row, 9).Value = DisplayNames.ForWorkType(person.WorkType);
            sheet.Cell(row, 10).Value = DisplayNames.ForContractType(person.ContractType);
            SetDate(sheet.Cell(row, 11), person.ContractEndDate);

            // Yıllık izin SAYI olarak yazılır: Excel'de toplanabilir, sıralanabilir
            if (person.AnnualLeaveDays is not null)
            {
                sheet.Cell(row, 12).Value = person.AnnualLeaveDays.Value;
            }
            sheet.Cell(row, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Zorunlu belgeler: "6 / 6". Eksikse turuncu.
            IXLCell documents = sheet.Cell(row, 13);
            documents.Value = $"{person.UploadedRequiredDocumentCount} / {requiredCount}";
            documents.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            if (person.UploadedRequiredDocumentCount < requiredCount)
            {
                documents.Style.Font.FontColor = Warning;
            }

            // Sağlık raporu: 30 gün içinde bitiyorsa turuncu, bittiyse kırmızı
            IXLCell healthReport = sheet.Cell(row, 14);
            SetDate(healthReport, person.HealthReportExpiresOn);
            if (person.HealthReportExpiresOn is not null)
            {
                int daysLeft = person.HealthReportExpiresOn.Value.DayNumber - today.DayNumber;
                if (daysLeft < 0)
                {
                    healthReport.Style.Font.FontColor = Danger;
                    healthReport.Style.Font.Bold = true;
                }
                else if (daysLeft <= ExpiryWarningDays)
                {
                    healthReport.Style.Font.FontColor = Warning;
                }
            }

            // Son giriş: Türkiye saatiyle; hiç girmediyse açıklama
            IXLCell lastLogin = sheet.Cell(row, 15);
            if (person.LastLoginAt is not null)
            {
                lastLogin.Value = AppTimeZone.ToTurkeyTime(person.LastLoginAt.Value);
                lastLogin.Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
            }
            else
            {
                lastLogin.Value = "Henüz giriş yapmadı";
                lastLogin.Style.Font.FontColor = Muted;
            }

            // Satır biçimi: zebra + ince ayırıcı
            IXLRange line = sheet.Range(row, 1, row, Columns.Length);
            line.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            line.Style.Border.BottomBorderColor = Divider;
            line.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            if ((row - HeaderRow) % 2 == 0)
            {
                line.Style.Fill.BackgroundColor = RowStripe;
            }

            // Kapalı hesap: bütün satır gri
            if (person.Status == AccountStatus.Closed)
            {
                line.Style.Font.FontColor = Muted;
            }

            sheet.Row(row).Height = 20;
            row++;
        }

        return row - 1;
    }

    // ---------- EN ALT: TOPLAM ----------
    private static void WriteTotal(IXLWorksheet sheet, int row, int count)
    {
        IXLCell total = sheet.Cell(row, 1);
        total.Value = $"Toplam: {count} kişi";
        total.Style.Font.Bold = true;
        total.Style.Font.FontColor = Dark;
    }

    // ---------- SAYFA AYARLARI ----------
    private static void ConfigureSheet(IXLWorksheet sheet, int lastRow)
    {
        // Aşağı kaydırırken başlıklar sabit kalsın
        sheet.SheetView.FreezeRows(HeaderRow);

        // Her sütunda Excel'in filtre okları (kayıt yoksa sadece başlık satırında)
        sheet.Range(HeaderRow, 1, Math.Max(lastRow, HeaderRow), Columns.Length).SetAutoFilter();

        // Yazdırma: A4 yatay, bütün sütunlar tek sayfa genişliğinde, başlık her sayfada tekrar
        sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);    // 1 sayfa genişlik, yükseklik serbest
        sheet.PageSetup.SetRowsToRepeatAtTop(HeaderRow, HeaderRow);
        sheet.PageSetup.Margins.Left = 0.4;
        sheet.PageSetup.Margins.Right = 0.4;
    }

    // ---------- YARDIMCILAR ----------
    // Tarih hücresi: Excel'de GERÇEK tarih olarak (sıralanabilir), görünüm "11.12.2026"
    private static void SetDate(IXLCell cell, DateOnly? date)
    {
        if (date is null)
        {
            return;
        }

        cell.Value = date.Value.ToDateTime(TimeOnly.MinValue);
        cell.Style.DateFormat.Format = "dd.MM.yyyy";
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // "+905321234567" -> "+90 532 123 45 67"
    private static string FormatPhone(string? phone)
    {
        if (phone is null || phone.Length != 13 || !phone.StartsWith("+90"))
        {
            return phone ?? string.Empty;
        }

        return $"+90 {phone[3..6]} {phone[6..9]} {phone[9..11]} {phone[11..13]}";
    }
}