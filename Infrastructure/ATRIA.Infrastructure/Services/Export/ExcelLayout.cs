using ClosedXML.Excel;
using ClosedXML.Excel.Drawings;

namespace ATRIA.Infrastructure.Services.Export;

// Atria'nın bütün Excel dosyalarında ORTAK görünüm: renkler, logolu başlık, sütun başlıkları, zebra satırlar, yazdırma ayarı.
// Kişiler ve toplantı tablosu bunu kullanır; yeni bir Excel aynı görünümü buradan alır.
// Yerleşim: 1-2. satır logo + başlık + oluşturulma/filtre bilgisi, 3. satır boş, 4. satır sütun başlıkları, 5+ veriler.
internal static class ExcelLayout
{
    // Atria renkleri
    public static readonly XLColor Navy = XLColor.FromHtml("#3443C9");
    public static readonly XLColor Dark = XLColor.FromHtml("#101828");
    public static readonly XLColor Muted = XLColor.FromHtml("#667085");
    public static readonly XLColor RowStripe = XLColor.FromHtml("#F6F7F9");
    public static readonly XLColor Divider = XLColor.FromHtml("#E4E7EC");
    public static readonly XLColor Warning = XLColor.FromHtml("#B54708");    // Turuncu: yaklaşan bitiş, eksik belge, geç yapıldı
    public static readonly XLColor Danger = XLColor.FromHtml("#B42318");     // Kırmızı: süresi dolmuş, gecikti

    public const int HeaderRow = 4;
    public const int FirstDataRow = HeaderRow + 1;

    // Logo ölçüleri (piksel). Oran korunur: önce yüksekliğe sığdırılır, çok genişse genişliğe.
    private const int LogoMaxHeight = 44;
    private const int LogoMaxWidth = 160;
    private const int LogoTopOffset = 7;        // 1. satırın üstünden boşluk
    private const int LogoTextGap = 12;         // Logo ile şirket adı arasındaki boşluk
    private const double IndentPixels = 9.0;    // Excel'de bir girinti (indent) adımı yaklaşık 9 piksel

    // Yeni sayfa: ortak yazı tipi
    public static IXLWorksheet AddSheet(XLWorkbook workbook, string name)
    {
        IXLWorksheet sheet = workbook.Worksheets.Add(name);
        sheet.Style.Font.FontName = "Calibri";
        sheet.Style.Font.FontSize = 11;
        return sheet;
    }

    // ---------- 1-2. SATIR: LOGO + BAŞLIK ----------
    // Logo varsa sol üste konur; başlık ve alt satır, girinti (indent) ile logonun sağından başlar.
    // Neden girinti? Excel'de resimler hücrelerin ÜSTÜNDE yüzer; yazıyı resmin yanına itmenin yolu girinti.
    public static void WriteTitle(IXLWorksheet sheet, string title, string subtitle, byte[]? logo)
    {
        int indent = 0;
        if (logo is not null)
        {
            int logoWidth = AddLogo(sheet, logo);
            indent = (int)Math.Ceiling((logoWidth + LogoTextGap) / IndentPixels);
        }

        IXLCell titleCell = sheet.Cell(1, 1);
        titleCell.Value = title;
        titleCell.Style.Font.Bold = true;
        titleCell.Style.Font.FontSize = 16;
        titleCell.Style.Font.FontColor = Dark;
        titleCell.Style.Alignment.Indent = indent;
        titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Bottom;   // Başlık alt satıra yakın: ikisi logonun ortasında toplanır

        IXLCell subtitleCell = sheet.Cell(2, 1);
        subtitleCell.Value = subtitle;
        subtitleCell.Style.Font.FontSize = 10;
        subtitleCell.Style.Font.FontColor = Muted;
        subtitleCell.Style.Alignment.Indent = indent;
        subtitleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        // İki satırın toplam yüksekliği (~59 piksel) logoyu üstten ve alttan boşlukla sarar
        sheet.Row(1).Height = 26;
        sheet.Row(2).Height = 18;
    }

    // ---------- 4. SATIR: SÜTUN BAŞLIKLARI ----------
    public static void WriteHeader(IXLWorksheet sheet, IReadOnlyList<ExcelColumn> columns)
    {
        for (int i = 0; i < columns.Count; i++)
        {
            sheet.Cell(HeaderRow, i + 1).Value = columns[i].Title;
            sheet.Column(i + 1).Width = columns[i].Width;
        }

        IXLRange header = sheet.Range(HeaderRow, 1, HeaderRow, columns.Count);
        header.Style.Font.Bold = true;
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Fill.BackgroundColor = Navy;
        header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        header.Style.Alignment.WrapText = true;    // Uzun başlıklar iki satıra sığsın

        sheet.Row(HeaderRow).Height = 32;
    }

    // ---------- VERİ SATIRI BİÇİMİ ----------
    // Zebra + ince ayırıcı. height null: satır yüksekliği içeriğe göre (metni kaydıran sütun varsa).
    public static IXLRange StyleDataRow(IXLWorksheet sheet, int row, int columnCount, double? height = 20)
    {
        IXLRange line = sheet.Range(row, 1, row, columnCount);
        line.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        line.Style.Border.BottomBorderColor = Divider;
        line.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        if ((row - HeaderRow) % 2 == 0)
        {
            line.Style.Fill.BackgroundColor = RowStripe;
        }

        if (height is not null)
        {
            sheet.Row(row).Height = height.Value;
        }

        return line;
    }

    // ---------- EN ALT: TOPLAM ----------
    public static void WriteTotal(IXLWorksheet sheet, int row, string text)
    {
        IXLCell total = sheet.Cell(row, 1);
        total.Value = text;
        total.Style.Font.Bold = true;
        total.Style.Font.FontColor = Dark;
    }

    // ---------- SAYFA AYARLARI ----------
    public static void FinishSheet(IXLWorksheet sheet, int lastRow, int columnCount)
    {
        // Aşağı kaydırırken başlıklar sabit kalsın
        sheet.SheetView.FreezeRows(HeaderRow);

        // Her sütunda Excel'in filtre okları (kayıt yoksa sadece başlık satırında)
        sheet.Range(HeaderRow, 1, Math.Max(lastRow, HeaderRow), columnCount).SetAutoFilter();

        // Yazdırma: A4 yatay, bütün sütunlar tek sayfa genişliğinde, başlık her sayfada tekrar
        sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.FitToPages(1, 0);    // 1 sayfa genişlik, yükseklik serbest
        sheet.PageSetup.SetRowsToRepeatAtTop(HeaderRow, HeaderRow);
        sheet.PageSetup.Margins.Left = 0.4;
        sheet.PageSetup.Margins.Right = 0.4;
    }

    // Dosyayı bellekte oluştur. MemoryStream disk/ağ kullanmaz; senkron SaveAs burada sorun değil.
    public static byte[] Save(XLWorkbook workbook)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    // ---------- HÜCRE YARDIMCILARI ----------
    // Tarih hücresi: Excel'de GERÇEK tarih olarak (sıralanabilir), görünüm "11.12.2026"
    public static void SetDate(IXLCell cell, DateOnly? date)
    {
        if (date is null)
        {
            return;
        }

        cell.Value = date.Value.ToDateTime(TimeOnly.MinValue);
        cell.Style.DateFormat.Format = "dd.MM.yyyy";
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // Tarih-saat hücresi (yerel saat verilir): "11.12.2026 14:30"
    public static void SetDateTime(IXLCell cell, DateTime localTime)
    {
        cell.Value = localTime;
        cell.Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
    }

    // Sayı hücresi: Excel'de toplanabilir, ortalı
    public static void SetNumber(IXLCell cell, int value)
    {
        cell.Value = value;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // Süre hücresi: Excel'de GERÇEK süre (toplanabilir, ortalaması alınabilir), görünüm "42:30" (saat 24'ü aşabilir)
    public static void SetDuration(IXLCell cell, long? seconds)
    {
        if (seconds is null)
        {
            return;
        }

        cell.Value = TimeSpan.FromSeconds(seconds.Value);
        cell.Style.NumberFormat.Format = "[h]:mm";
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // Ondalıklı sayı hücresi (gün sayısı gibi): "1,5"; tam sayıysa "2" ("0.#" tam sayıda sona nokta koyar, Genel koymaz)
    public static void SetDecimal(IXLCell cell, decimal value)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = "General";
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    // Saat hücresi: "09:12"
    public static void SetTime(IXLCell cell, TimeOnly? time)
    {
        if (time is null)
        {
            return;
        }

        cell.Value = time.Value.ToTimeSpan();
        cell.Style.NumberFormat.Format = "hh:mm";
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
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
}

// Sütun: başlık + genişlik (karakter). Sabit genişlik: dosya her bilgisayarda aynı görünür.
internal record ExcelColumn(string Title, double Width);