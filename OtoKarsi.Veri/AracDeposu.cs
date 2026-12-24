using System.Globalization;
using System.Text;
using System.Text.Json;

namespace OtoKarsi.Veri;

/// <summary>Araç listesi üzerinde arama ve filtreleme.</summary>
public class AracDeposu
{
    public static string KaynakKlasoru => Path.Combine(AppContext.BaseDirectory, "Kaynak");

    private readonly List<Arac> _araclar;
    private readonly Dictionary<int, Arac> _numarayla;

    public AracDeposu(IEnumerable<Arac> araclar)
    {
        _araclar = araclar.ToList();
        _numarayla = _araclar.ToDictionary(a => a.Id);
    }

    public Arac? Bul(int id) => _numarayla.GetValueOrDefault(id);

    public IReadOnlyList<Arac> Hepsi => _araclar;

    /// <summary>Programla gelen hazır araç listesi (veritabanı ilk kez oluşurken kullanılır).</summary>
    public static List<Arac> HazirListeyiOku()
    {
        using var dosya = File.OpenRead(Path.Combine(KaynakKlasoru, "araclar.json"));
        return JsonSerializer.Deserialize<List<Arac>>(dosya, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("araclar.json boş.");
    }

    public List<string> Markalar() => Secenekler(a => [a.Marka]);
    public List<string> Modeller(string marka) => _araclar.Where(a => a.Marka == marka).Select(a => a.Model).Distinct().ToList();
    public List<string> Ulkeler() => Secenekler(a => [a.Ulke]);
    public List<string> Kasalar() => Secenekler(a => [a.Kasa]);
    public List<string> Yakitlar() => Secenekler(a => a.Yakitlar);

    public List<Arac> Ara(AracFiltre f)
    {
        // Yazılan her sözcük araçta geçmeli: "elektrikli suv", "skoda", "togg"
        var sozcukler = Sadelestir(f.Metin).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var sonuc = _araclar.Where(a =>
            (string.IsNullOrEmpty(f.Marka) || a.Marka == f.Marka) &&
            (string.IsNullOrEmpty(f.Model) || a.Model == f.Model) &&
            (f.Ulkeler.Count == 0 || f.Ulkeler.Contains(a.Ulke)) &&
            (f.Kasalar.Count == 0 || f.Kasalar.Contains(a.Kasa)) &&
            (f.Yakitlar.Count == 0 || a.Yakitlar.Any(f.Yakitlar.Contains)) &&
            (f.FiyatMin is null || a.Fiyat >= f.FiyatMin) &&
            (f.FiyatMax is null || a.Fiyat <= f.FiyatMax) &&
            (f.BeygirMin is null || a.Beygir >= f.BeygirMin) &&
            (f.SifirYuzMax is null || a.SifirYuz <= f.SifirYuzMax) &&
            (f.MenzilMin is null || a.Menzil >= f.MenzilMin) &&
            MetinUyar(a, sozcukler));

        return (f.Siralama switch
        {
            Siralama.FiyatArtan => sonuc.OrderBy(a => a.Fiyat),
            Siralama.FiyatAzalan => sonuc.OrderByDescending(a => a.Fiyat),
            Siralama.Beygir => sonuc.OrderByDescending(a => a.Beygir),
            Siralama.Hizlanma => sonuc.OrderBy(a => a.SifirYuz),
            Siralama.Menzil => sonuc.OrderByDescending(a => a.Menzil),
            _ => sonuc
        }).ToList();
    }

    private static bool MetinUyar(Arac a, string[] sozcukler)
    {
        if (sozcukler.Length == 0) return true;
        var metin = Sadelestir($"{a.Marka} {a.Model} {a.Ulke} {a.Kasa} {a.YakitMetni}");
        return sozcukler.All(metin.Contains);
    }

    /// <summary>Büyük/küçük harf, Türkçe i/ı ve aksan farkını kaldırır: "Škoda" ile "skoda" eşleşir.</summary>
    public static string Sadelestir(string metin)
    {
        var sb = new StringBuilder(metin.Length);
        foreach (var c in metin.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(c == 'ı' ? 'i' : char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    private List<string> Secenekler(Func<Arac, IEnumerable<string>> alan) =>
        _araclar.SelectMany(alan).Distinct()
            .Order(StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true)).ToList();
}
