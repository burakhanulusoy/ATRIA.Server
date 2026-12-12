using System.Globalization;
using System.Text;

namespace ATRIA.Application.Features.Messaging.Helpers;

// Kanal adları (tasarımdaki gibi: "#genel-duyurular", "#yazilim-kati", "#maliye-kati").
public static class ChannelNames
{
    public const string General = "genel-duyurular";
    public const string GeneralDescription = "Şirketin duyuru kanalı. Herkes okur; müdür ve İnsan Kaynakları yazar.";

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // "İdari Ofis" -> "idari-ofis-kati"
    public static string ForDepartment(string departmentName)
    {
        string lowered = departmentName.ToLower(Turkish);
        var builder = new StringBuilder();

        foreach (char character in lowered)
        {
            char mapped = MapTurkishCharacter(character);

            if (char.IsAsciiLetterLower(mapped) || char.IsAsciiDigit(mapped))
            {
                builder.Append(mapped);
            }
            else
            {
                builder.Append('-');   // Boşluk ve diğer işaretler tire olur
            }
        }

        // Ardışık, baştaki ve sondaki tireleri temizle: "-idari--ofis-" -> "idari-ofis"
        string slug = string.Join('-', builder.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        return $"{slug}-kati";
    }

    public static string DescriptionForDepartment(string departmentName)
    {
        return $"{departmentName} departmanının ortak kanalı. Departmana katılan herkes otomatik eklenir.";
    }

    private static char MapTurkishCharacter(char character)
    {
        switch (character)
        {
            case 'ç': return 'c';
            case 'ğ': return 'g';
            case 'ı': return 'i';
            case 'ö': return 'o';
            case 'ş': return 's';
            case 'ü': return 'u';
            default: return character;
        }
    }
}