using System.Drawing.Drawing2D;
using System.Text;
using DevExpress.Utils.Svg;
using OtoKarsi.Veri;

namespace OtoKarsi;

/// <summary>Fotoğrafları dosyayı kilitlemeden yükler; tablodaki küçük resimleri bellekte tutar.</summary>
public static class Resimler
{
    private static readonly Dictionary<string, Image?> _kucukler = [];

    public static Image? Yukle(string yol)
    {
        if (!File.Exists(yol)) return null;
        try { return Image.FromStream(new MemoryStream(File.ReadAllBytes(yol))); }
        catch (ArgumentException) { return null; } // bozuk ya da resim olmayan dosya
    }

    /// <summary>Fotoğrafı verilen ölçüyü dolduracak biçimde kırparak küçültür.</summary>
    public static Image? Kucuk(Arac a, int genislik, int yukseklik)
    {
        if (a.Resim == "") return null;
        var anahtar = $"{a.ResimYolu}|{genislik}x{yukseklik}";
        if (_kucukler.TryGetValue(anahtar, out var hazir)) return hazir;

        using var asil = Yukle(a.ResimYolu);
        return _kucukler[anahtar] = asil is null ? null : Kirp(asil, genislik, yukseklik);
    }

    private static Bitmap Kirp(Image asil, int genislik, int yukseklik)
    {
        var oran = Math.Max((float)genislik / asil.Width, (float)yukseklik / asil.Height);
        float g = asil.Width * oran, y = asil.Height * oran;
        var kucuk = new Bitmap(genislik, yukseklik);
        using var cizim = Graphics.FromImage(kucuk);
        cizim.InterpolationMode = InterpolationMode.HighQualityBicubic;
        cizim.PixelOffsetMode = PixelOffsetMode.HighQuality;
        cizim.DrawImage(asil, (genislik - g) / 2, (yukseklik - y) / 2, g, y);
        return kucuk;
    }

    /// <summary>24x24'lük çizgilerden altın renkli menü simgesi üretir.</summary>
    public static SvgImage Simge(string cizim)
    {
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><g fill='none' stroke='#D4AF37' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'>{cizim}</g></svg>";
        using var akis = new MemoryStream(Encoding.UTF8.GetBytes(svg));
        return SvgImage.FromStream(akis);
    }
}
