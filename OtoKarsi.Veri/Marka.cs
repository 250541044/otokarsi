using System.Text.Json;

namespace OtoKarsi.Veri;

/// <summary>Marka sayfasında gösterilen bilgiler (Kaynak/markalar.json).</summary>
public class Marka
{
    public string Ad { get; set; } = "";
    /// <summary>Ana sayfadaki ülke sekmesi: jp, de, fr ... eu</summary>
    public string Grup { get; set; } = "";
    public string Bayrak { get; set; } = "";
    public string Ulke { get; set; } = "";
    public string Sehir { get; set; } = "";
    public string Kurulus { get; set; } = "";
    public string Foto { get; set; } = "";
    /// <summary>Fotoğraf kırpılırken dikeyde hangi yüzdenin ortalanacağı.</summary>
    public int FotoKonum { get; set; } = 50;
    public string FotografKunyesi { get; set; } = "";
    public string Logo { get; set; } = "";

    public string FotoYolu => Path.Combine(AracDeposu.KaynakKlasoru, "Sehirler", Foto);
    public string LogoYolu => Path.Combine(AracDeposu.KaynakKlasoru, "Logolar", Logo);
}

/// <summary>Ana sayfadaki ülke sekmesi.</summary>
public record UlkeGrubu(string Kod, string Ad, string Baslik);

public static class MarkaListesi
{
    private static List<Marka>? _hepsi;

    public static IReadOnlyList<Marka> Hepsi => _hepsi ??= Oku();

    public static readonly IReadOnlyList<UlkeGrubu> Gruplar =
    [
        new("jp", "Japonya", "Japon markaları"), new("de", "Almanya", "Alman markaları"), new("fr", "Fransa", "Fransız markaları"),
        new("kr", "Güney Kore", "Kore markaları"), new("cn", "Çin", "Çin markaları"), new("it", "İtalya", "İtalyan markaları"),
        new("us", "ABD", "Amerikan markaları"), new("gb", "İngiltere", "İngiliz markaları"), new("tr", "Türkiye", "Türk markaları"),
        new("eu", "Diğer Avrupa", "Çekya, İspanya, İsveç ve Romanya")
    ];

    private static readonly Dictionary<string, string> Kodlar = new()
    {
        ["Japonya"] = "jp", ["Almanya"] = "de", ["Fransa"] = "fr", ["Güney Kore"] = "kr", ["Kore"] = "kr", ["Çin"] = "cn", ["İtalya"] = "it",
        ["ABD"] = "us", ["İngiltere"] = "gb", ["Türkiye"] = "tr", ["Çekya"] = "cz", ["İspanya"] = "es", ["İsveç"] = "se", ["Romanya"] = "ro"
    };

    /// <summary>Hazır listede olmayan (yönetimden eklenmiş) marka için sade bir kayıt döner.</summary>
    public static Marka Bul(string ad, string ulke) =>
        Hepsi.FirstOrDefault(m => m.Ad == ad) ?? new Marka { Ad = ad, Ulke = ulke, Bayrak = BayrakKodu(ulke) };

    /// <summary>"Türkiye" ya da "Sakarya, Türkiye" → "tr". Bilinmiyorsa boş döner.</summary>
    public static string BayrakKodu(string yer) =>
        Kodlar.GetValueOrDefault(yer.Split(',')[^1].Trim()) ?? Kodlar.FirstOrDefault(k => yer.EndsWith(k.Key)).Value ?? "";

    /// <summary>Kendi sekmesi olmayan ülkeler "eu" (Diğer Avrupa) grubundadır.</summary>
    public static string GrupKodu(string ulke) => BayrakKodu(ulke) is var kod && Gruplar.Any(g => g.Kod == kod) ? kod : "eu";

    public static string BayrakYolu(string kod) => Path.Combine(AracDeposu.KaynakKlasoru, "Bayraklar", kod + ".png");

    private static List<Marka> Oku()
    {
        using var dosya = File.OpenRead(Path.Combine(AracDeposu.KaynakKlasoru, "markalar.json"));
        return JsonSerializer.Deserialize<List<Marka>>(dosya, JsonSerializerOptions.Web) ?? [];
    }
}
