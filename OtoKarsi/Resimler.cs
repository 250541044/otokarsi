using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.Text;
using DevExpress.Utils.Svg;
using OtoKarsi.Veri;

namespace OtoKarsi;

/// <summary>Fotoğrafları dosyayı kilitlemeden yükler; tablodaki küçük resimleri bellekte tutar.</summary>
public static class Resimler
{
    private const int IsciSayisi = 3;

    private static readonly ConcurrentDictionary<string, Image?> _kucukler = new();
    // Son istenen fotoğraf önce hazırlanır: hızlı kaydırınca geçilen kartlar değil ekrandakiler beklemesin
    private static readonly Stack<(string Anahtar, Func<Image?> Yap, Action Hazir)> _sira = new();
    private static readonly HashSet<string> _istenen = [];
    private static int _calisan, _surum;

    /// <summary>Fotoğraf hazırsa verir. Değilse null döner, arka planda hazırlayıp haber verir; ekran beklemez.</summary>
    private static Image? Arkada(string anahtar, Func<Image?> yap, Action hazir)
    {
        if (_kucukler.TryGetValue(anahtar, out var resim)) return resim;
        lock (_sira)
        {
            if (!_istenen.Add(anahtar)) return null;
            _sira.Push((anahtar, yap, hazir));
            if (_calisan >= IsciSayisi) return null;
            _calisan++;
        }
        _ = Task.Run(SirayiBitir);
        return null;
    }

    private static void SirayiBitir()
    {
        while (true)
        {
            (string Anahtar, Func<Image?> Yap, Action Hazir) is_;
            int surum;
            lock (_sira)
            {
                if (!_sira.TryPop(out is_)) { _calisan--; return; }
                surum = _surum;
            }
            var oldu = false;
            try
            {
                var resim = is_.Yap();
                // Bu sırada veritabanı değiştiyse aynı numara başka ilanındır
                if (oldu = surum == Volatile.Read(ref _surum) || !is_.Anahtar.StartsWith("ilan")) _kucukler[is_.Anahtar] = resim;
            }
            catch (Exception hata) when (hata is KayitHatasi or IOException or ArgumentException) { } // kart bir sonraki çizimde yeniden dener
            lock (_sira) _istenen.Remove(is_.Anahtar);
            if (oldu) is_.Hazir();
        }
    }

    public static Image? Yukle(string yol)
    {
        if (!File.Exists(yol)) return null;
        try { return Image.FromStream(new MemoryStream(File.ReadAllBytes(yol))); }
        catch (ArgumentException) { return null; } // bozuk ya da resim olmayan dosya
    }

    /// <summary>Veritabanı değişince ilan numaraları başka ilanları gösterir, eski fotoğraflar kalmasın.</summary>
    public static void IlanlariUnut()
    {
        Interlocked.Increment(ref _surum);
        foreach (var anahtar in _kucukler.Keys.Where(k => k.StartsWith("ilan"))) _kucukler.TryRemove(anahtar, out _);
    }

    /// <summary>Fotoğrafı verilen ölçüyü dolduracak biçimde kırparak küçültür.</summary>
    public static Image? Kucuk(Arac a, int genislik, int yukseklik)
    {
        if (a.Resim == "") return null;
        var anahtar = Anahtar(a, genislik, yukseklik);
        return _kucukler.TryGetValue(anahtar, out var hazir) ? hazir : _kucukler[anahtar] = Hazirla(a, genislik, yukseklik);
    }

    /// <summary>Kartlar için: hazır değilse null döner, fotoğraf arka planda küçültülünce haber verir.</summary>
    public static Image? Kucuk(Arac a, int genislik, int yukseklik, Action hazir) =>
        a.Resim == "" ? null : Arkada(Anahtar(a, genislik, yukseklik), () => Hazirla(a, genislik, yukseklik), hazir);

    private static string Anahtar(Arac a, int genislik, int yukseklik) => $"{a.ResimYolu}|{genislik}x{yukseklik}";

    private static Image? Hazirla(Arac a, int genislik, int yukseklik)
    {
        using var asil = Yukle(a.ResimYolu);
        return asil is null ? null : Kirp(asil, genislik, yukseklik);
    }

    /// <summary>İlanın kendi fotoğrafı, yoksa modelin fotoğrafı.</summary>
    public static Image? IlanFotografi(Ilan ilan, int genislik, int yukseklik)
    {
        var arac = Uygulama.Araclar.Bul(ilan.AracId);
        if (ilan.FotografNo == 0) return arac is null ? null : Kucuk(arac, genislik, yukseklik);
        var anahtar = Anahtar(ilan, genislik, yukseklik);
        if (_kucukler.TryGetValue(anahtar, out var hazir)) return hazir;
        try { return _kucukler[anahtar] = Hazirla(Uygulama.Db, ilan, genislik, yukseklik); }
        catch (BaglantiHatasi) { return arac is null ? null : Kucuk(arac, genislik, yukseklik); }
    }

    /// <summary>Hazır değilse null döner; fotoğraf veritabanından arka planda okununca haber verir.</summary>
    public static Image? IlanFotografi(Ilan ilan, int genislik, int yukseklik, Action hazir)
    {
        if (ilan.FotografNo == 0) return Uygulama.Araclar.Bul(ilan.AracId) is { } arac ? Kucuk(arac, genislik, yukseklik, hazir) : null;
        var db = Uygulama.Db;
        return Arkada(Anahtar(ilan, genislik, yukseklik), () => Hazirla(db, ilan, genislik, yukseklik), hazir);
    }

    private static string Anahtar(Ilan ilan, int genislik, int yukseklik) => $"ilan{ilan.Id}.{ilan.FotografNo}|{genislik}x{yukseklik}";

    private static Image? Hazirla(Veritabani db, Ilan ilan, int genislik, int yukseklik)
    {
        if (db.Ilanlar.Fotograf(ilan.Id) is not { } veri) return null;
        using var asil = Image.FromStream(new MemoryStream(veri));
        return Kirp(asil, genislik, yukseklik);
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
