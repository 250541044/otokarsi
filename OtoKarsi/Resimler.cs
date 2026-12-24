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

    /// <summary>Veritabanı değişince ilan numaraları başka ilanları gösterir, eski fotoğraflar kalmasın.</summary>
    public static void IlanlariUnut()
    {
        foreach (var anahtar in _kucukler.Keys.Where(k => k.StartsWith("ilan")).ToList()) _kucukler.Remove(anahtar);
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

    /// <summary>İlanın kendi fotoğrafı, yoksa modelin fotoğrafı.</summary>
    public static Image? IlanFotografi(Ilan ilan, int genislik, int yukseklik)
    {
        var arac = Uygulama.Araclar.Bul(ilan.AracId);
        if (ilan.FotografNo == 0) return arac is null ? null : Kucuk(arac, genislik, yukseklik);
        var anahtar = $"ilan{ilan.Id}.{ilan.FotografNo}|{genislik}x{yukseklik}";
        if (_kucukler.TryGetValue(anahtar, out var hazir)) return hazir;
        byte[]? veri;
        try { veri = Uygulama.Db.Ilanlar.Fotograf(ilan.Id); }
        catch (BaglantiHatasi) { return arac is null ? null : Kucuk(arac, genislik, yukseklik); }
        if (veri is null) return null;
        using var asil = Image.FromStream(new MemoryStream(veri));
        return _kucukler[anahtar] = Kirp(asil, genislik, yukseklik);
    }

    /// <summary>Fotoğrafı küçültüp JPEG yapar. Konum gibi gizli bilgiler yeni dosyaya geçmez.</summary>
    public static byte[] JpegYap(string yol, int enUzunKenar)
    {
        using var asil = Yukle(yol) ?? throw new IOException("Fotoğraf açılamadı.");
        // Telefon fotoğrafı yan durabilir, doğru yön dosyanın içinde yazar
        const int yonBilgisi = 0x0112;
        if (asil.PropertyIdList.Contains(yonBilgisi))
            asil.RotateFlip(asil.GetPropertyItem(yonBilgisi)!.Value![0] switch
            {
                3 => RotateFlipType.Rotate180FlipNone, 6 => RotateFlipType.Rotate90FlipNone, 8 => RotateFlipType.Rotate270FlipNone,
                _ => RotateFlipType.RotateNoneFlipNone
            });
        var oran = Math.Min(1f, (float)enUzunKenar / Math.Max(asil.Width, asil.Height));
        using var kucuk = Kirp(asil, Math.Max(1, (int)(asil.Width * oran)), Math.Max(1, (int)(asil.Height * oran)));
        using var akis = new MemoryStream();
        kucuk.Save(akis, System.Drawing.Imaging.ImageFormat.Jpeg);
        return akis.ToArray();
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
