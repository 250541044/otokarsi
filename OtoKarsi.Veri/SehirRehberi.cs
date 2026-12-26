using System.Globalization;
using System.Text.Json;

namespace OtoKarsi.Veri;

/// <param name="Dosya">Kaynak/Yerler içindeki fotoğraf.</param>
/// <param name="Kunye">Fotoğrafı çeken ve lisansı.</param>
public record GezilecekYer(string Ad, string Aciklama, string Dosya, string Kunye)
{
    public string FotografYolu => Path.Combine(AracDeposu.KaynakKlasoru, "Yerler", Dosya);
}

/// <summary>Haritadaki il: sınır çizimi ve gezilecek yerleri.</summary>
/// <param name="Sinir">SVG yol metni; birimi haritanın kendi birimidir.</param>
public record HaritaIli(string Ad, string Sinir, double MerkezX, double MerkezY, IReadOnlyList<GezilecekYer> Yerler);

/// <summary>Türkiye haritası sayfasının verisi.</summary>
public static class SehirRehberi
{
    /// <summary>Haritanın birim cinsinden boyu.</summary>
    public const double Genislik = 1000, Yukseklik = 430;

    public static readonly IReadOnlyDictionary<string, HaritaIli> Iller = Oku().ToDictionary(i => i.Ad);

    // Sınırlar çizilirken kullanılan dönüşüm: enlem ve boylam bu sayılarla haritanın birimine çevrilir
    private const double XCarpan = 51.751023, XEk = -1324.197069, YCarpan = -66.591124, YEk = 2809.418084;
    /// <summary>Çizimde kıyılar sadeleştirildi: denize düşmüş görünen nokta bu kadar yakındaki ile sayılır (yaklaşık 15 km).</summary>
    private const double KiyiPayi = 10;

    private static readonly Lazy<List<(string Il, (double X, double Y)[] Kose)>> Cokgenler = new(() =>
        Iller.Values.SelectMany(i => i.Sinir.Split('Z', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(p => (i.Ad, Koseler(p)))).ToList());

    /// <summary>Noktanın bulunduğu il. Türkiye dışındaysa null.</summary>
    public static string? IlBul(Konum k)
    {
        // Kırıkkale gibi sınıra bitişik merkezler sadeleştirilmiş çizimde komşu ile düşebilir: merkeze 4 km'den yakınsa il bellidir
        var merkez = SehirOnerisi.Sehirler.MinBy(s => k.Uzaklik(new Konum(s.Value.Enlem, s.Value.Boylam)));
        if (k.Uzaklik(new Konum(merkez.Value.Enlem, merkez.Value.Boylam)) < 4000) return merkez.Key;

        var x = XCarpan * k.Boylam + XEk;
        var y = YCarpan * k.Enlem + YEk;
        foreach (var (il, kose) in Cokgenler.Value) if (IcindeMi(kose, x, y)) return il;
        var yakin = Cokgenler.Value.MinBy(c => Uzaklik(c.Kose, x, y));
        return Uzaklik(yakin.Kose, x, y) <= KiyiPayi ? yakin.Il : null;
    }

    private static (double X, double Y)[] Koseler(string yol) => yol.TrimStart('M').Split(" L").Select(n =>
    {
        var xy = n.Split(',');
        return (double.Parse(xy[0], CultureInfo.InvariantCulture), double.Parse(xy[1], CultureInfo.InvariantCulture));
    }).ToArray();

    /// <summary>Noktadan sağa çizilen çizgi sınırı tek sayıda kesiyorsa nokta içeridedir.</summary>
    private static bool IcindeMi((double X, double Y)[] kose, double x, double y)
    {
        var icinde = false;
        for (int i = 0, j = kose.Length - 1; i < kose.Length; j = i++)
        {
            var (a, b) = (kose[i], kose[j]);
            if (a.Y > y != b.Y > y && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) icinde = !icinde;
        }
        return icinde;
    }

    private static double Uzaklik((double X, double Y)[] kose, double x, double y) => kose.Min(k => Math.Sqrt((k.X - x) * (k.X - x) + (k.Y - y) * (k.Y - y)));

    private static List<HaritaIli> Oku() => JsonSerializer.Deserialize<List<HaritaIli>>(
        File.ReadAllText(Path.Combine(AracDeposu.KaynakKlasoru, "harita.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
}
