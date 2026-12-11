using System.Xml;
using System.Xml.Linq;

namespace ATRIA.Application.Helpers;

// Resim dosyaları için küçük kontroller (resim kütüphanesi gerekmeden).
// - PNG/JPG: dosyanın başlık baytlarından genişlik ve yükseklik okunur.
// - SVG: içinde çalışabilecek kod (JavaScript) var mı diye bakılır.
public static class ImageInspector
{
    // Genişlik ve yükseklik (piksel). Okunamazsa null.
    public static (int Width, int Height)? GetSize(byte[] data, string contentType)
    {
        if (contentType == "image/png")
        {
            return GetPngSize(data);
        }

        if (contentType == "image/jpeg")
        {
            return GetJpegSize(data);
        }

        return null;
    }

    // PNG: 8 baytlık imzadan sonra "IHDR" bölümü gelir. Genişlik 16., yükseklik 20. bayttan başlar.
    // Her biri 4 bayt, büyük sondan (big-endian): en anlamlı bayt önce.
    private static (int Width, int Height)? GetPngSize(byte[] data)
    {
        if (data.Length < 24)
        {
            return null;
        }

        int width = (data[16] << 24) | (data[17] << 16) | (data[18] << 8) | data[19];
        int height = (data[20] << 24) | (data[21] << 16) | (data[22] << 8) | data[23];
        return (width, height);
    }

    // JPEG: dosya "bölümlerden" (marker) oluşur; her biri FF xx ile başlar ve uzunluğunu söyler.
    // Boyut, "SOF" (Start Of Frame) bölümündedir. Bölümleri tek tek atlayarak SOF'u arıyoruz.
    private static (int Width, int Height)? GetJpegSize(byte[] data)
    {
        int position = 2;   // İlk 2 bayt FF D8 (JPEG imzası)

        while (position + 9 < data.Length)
        {
            if (data[position] != 0xFF)
            {
                return null;   // Bozuk dosya
            }

            byte marker = data[position + 1];

            // Dolgu baytı (FF FF): bir ilerle
            if (marker == 0xFF)
            {
                position++;
                continue;
            }

            // SOF bölümleri C0-CF arası; ama C4 (Huffman tablosu), C8 ve CC (diğer tablolar) SOF değildir
            bool isStartOfFrame = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
            if (isStartOfFrame)
            {
                // SOF düzeni: FF xx | uzunluk (2) | hassasiyet (1) | yükseklik (2) | genişlik (2)
                int height = (data[position + 5] << 8) | data[position + 6];
                int width = (data[position + 7] << 8) | data[position + 8];
                return (width, height);
            }

            // Bu bölümü atla: 2 bayt marker + bölümün kendi uzunluğu
            int length = (data[position + 2] << 8) | data[position + 3];
            position += 2 + length;
        }

        return null;
    }

    // SVG bir XML belgesidir ve içine JavaScript konabilir. Logo herkese açık adresten sunulduğu için
    // çalışabilecek HER ŞEY reddedilir: <script>, <foreignObject>, onclick gibi olay nitelikleri,
    // ve dışarıya giden bağlantılar (href="javascript:..." ya da "https://..." gibi).
    public static bool IsSafeSvg(byte[] data)
    {
        try
        {
            // DTD kapalı: XML'in dış dosya okuma özelliği (XXE saldırısı) kullanılamasın
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            };

            using var reader = XmlReader.Create(new MemoryStream(data), settings);
            XDocument document = XDocument.Load(reader);

            if (document.Root is null || document.Root.Name.LocalName != "svg")
            {
                return false;   // SVG değil
            }

            foreach (XElement element in document.Descendants())
            {
                string elementName = element.Name.LocalName.ToLowerInvariant();
                if (elementName == "script" || elementName == "foreignobject")
                {
                    return false;
                }

                foreach (XAttribute attribute in element.Attributes())
                {
                    string attributeName = attribute.Name.LocalName.ToLowerInvariant();

                    // onload, onclick, onmouseover...
                    if (attributeName.StartsWith("on"))
                    {
                        return false;
                    }

                    // Sadece belge içi bağlantılara izin var: href="#gradyan1"
                    if (attributeName == "href" && !attribute.Value.TrimStart().StartsWith('#'))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
        catch (XmlException)
        {
            return false;   // Geçerli bir XML değil
        }
    }
}