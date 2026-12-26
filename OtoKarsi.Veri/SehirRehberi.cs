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

    private static List<HaritaIli> Oku() => JsonSerializer.Deserialize<List<HaritaIli>>(
        File.ReadAllText(Path.Combine(AracDeposu.KaynakKlasoru, "harita.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
}
