using System.Text.Json;

namespace OtoKarsi.Veri;

public enum Iklim { SertKis, Sicak, BuyukSehir, Yagisli, Dengeli }

/// <summary>Bir ilin yeri ve son iki yılın (Aralık 2024 - Kasım 2026) hava arşivinden sayılan günlerin yıllık ortalaması. Kaynak: Open-Meteo.</summary>
/// <param name="DonGunu">En düşük sıcaklığın 0 derecenin altına indiği gün sayısı.</param>
/// <param name="SicakGun">En yüksek sıcaklığın 30 dereceye ulaştığı gün sayısı.</param>
/// <param name="YagisliGun">En az 1 mm yağış düşen gün sayısı.</param>
public record SehirIklimi(string Ad, double Enlem, double Boylam, int DonGunu, int SicakGun, int YagisliGun)
{
    // Buralarda araç seçimini havadan çok trafik ve park yeri belirler
    private static readonly string[] BuyukSehirler = ["Ankara", "Bursa", "İstanbul", "İzmir"];

    /// <summary>Sınırlar arşivdeki gün sayılarına göredir.</summary>
    public Iklim Iklim =>
        BuyukSehirler.Contains(Ad) ? Iklim.BuyukSehir
        : SicakGun >= 100 ? Iklim.Sicak
        : DonGunu >= 80 ? Iklim.SertKis
        : YagisliGun >= 120 ? Iklim.Yagisli
        : Iklim.Dengeli;
}

/// <summary>Şehrin son iki yıldaki iklimine göre araç önerir. Kurallar basittir: kasa ve yakıt tipine bakar, uygunları fiyata göre sıralar.</summary>
public static class SehirOnerisi
{
    public record Profil(string Baslik, string Etiket, string Neden, Func<Arac, bool> Uygun);

    public static readonly IReadOnlyDictionary<string, SehirIklimi> Sehirler = Oku().ToDictionary(s => s.Ad);

    private static readonly Dictionary<Iklim, Profil> Profiller = new()
    {
        [Iklim.SertKis] = new("Uzun ve soğuk kış", "Sert kış profili", "Yüksek gövde, karlı ve bozuk yolda rahat",
            a => a.Kasa == "SUV" && a.Yakitlar.Any(y => y != "Elektrikli")),
        [Iklim.Sicak] = new("Uzun ve sıcak yaz", "Sıcak iklim profili", "Hibrit motor, şehir içinde yakıttan kazandırır",
            a => a.Kasa is "SUV" or "Sedan" && a.Yakitlar.Contains("Hibrit")),
        [Iklim.BuyukSehir] = new("Yoğun trafik, dar park yeri", "Şehir içi profili", "Küçük gövde, dur-kalk trafikte az yakar",
            a => a.Kasa == "Hatchback" && a.Yakitlar.Any(y => y is "Hibrit" or "Elektrikli")),
        [Iklim.Yagisli] = new("Bol yağış", "Yağışlı iklim profili", "Yüksek gövde ve hibrit güç, ıslak yolda rahat",
            a => a.Kasa == "SUV" && a.Yakitlar.Contains("Hibrit")),
        [Iklim.Dengeli] = new("Kışı ve yazı dengeli", "Dengeli iklim profili", "Şehirde ve uzun yolda dengeli",
            a => a.Kasa is "Sedan" or "Hatchback" && a.Yakitlar.Any(y => y != "Elektrikli"))
    };

    public static Profil ProfilGetir(string sehir) => Profiller[Sehirler[sehir].Iklim];

    /// <summary>Her markadan en fazla bir araç olacak şekilde en uygun fiyatlı üç araç.</summary>
    public static List<Arac> Oner(string sehir, IEnumerable<Arac> araclar) =>
        araclar.Where(ProfilGetir(sehir).Uygun).OrderBy(a => a.Fiyat).DistinctBy(a => a.Marka).Take(3).ToList();

    private static List<SehirIklimi> Oku() => JsonSerializer.Deserialize<List<SehirIklimi>>(
        File.ReadAllText(Path.Combine(AracDeposu.KaynakKlasoru, "iklim.json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
}
