namespace OtoKarsi.Veri;

public enum Iklim { SertKis, Sicak, BuyukSehir, Yagisli }

/// <summary>Şehrin genel iklimine göre araç önerir. Kurallar basittir: kasa ve yakıt tipine bakar, uygunları fiyata göre sıralar.</summary>
public static class SehirOnerisi
{
    public record Profil(string Baslik, string Etiket, string Neden, Func<Arac, bool> Uygun);

    public static readonly IReadOnlyDictionary<string, Iklim> Sehirler = new Dictionary<string, Iklim>
    {
        ["Adana"] = Iklim.Sicak, ["Ankara"] = Iklim.BuyukSehir, ["Antalya"] = Iklim.Sicak, ["Ardahan"] = Iklim.SertKis, ["Artvin"] = Iklim.Yagisli,
        ["Bursa"] = Iklim.BuyukSehir, ["Diyarbakır"] = Iklim.Sicak, ["Elazığ"] = Iklim.SertKis, ["Erzurum"] = Iklim.SertKis, ["İstanbul"] = Iklim.BuyukSehir,
        ["İzmir"] = Iklim.BuyukSehir, ["Kars"] = Iklim.SertKis, ["Mersin"] = Iklim.Sicak, ["Rize"] = Iklim.Yagisli, ["Sivas"] = Iklim.SertKis,
        ["Şanlıurfa"] = Iklim.Sicak, ["Trabzon"] = Iklim.Yagisli, ["Van"] = Iklim.SertKis
    };

    private static readonly Dictionary<Iklim, Profil> Profiller = new()
    {
        [Iklim.SertKis] = new("Uzun ve karlı kış", "Sert kış profili", "Yüksek gövde, karlı ve bozuk yolda rahat",
            a => a.Kasa == "SUV" && a.Yakitlar.Any(y => y != "Elektrikli")),
        [Iklim.Sicak] = new("Uzun ve sıcak yaz", "Sıcak iklim profili", "Hibrit motor, şehir içinde yakıttan kazandırır",
            a => a.Kasa is "SUV" or "Sedan" && a.Yakitlar.Contains("Hibrit")),
        [Iklim.BuyukSehir] = new("Yoğun trafik, dar park yeri", "Şehir içi profili", "Küçük gövde, dur-kalk trafikte az yakar",
            a => a.Kasa == "Hatchback" && a.Yakitlar.Any(y => y is "Hibrit" or "Elektrikli")),
        [Iklim.Yagisli] = new("Bol yağış, dik yollar", "Yağışlı iklim profili", "Yüksek gövde ve hibrit güç, yokuşta rahat",
            a => a.Kasa == "SUV" && a.Yakitlar.Contains("Hibrit"))
    };

    public static Profil ProfilGetir(string sehir) => Profiller[Sehirler[sehir]];

    /// <summary>Her markadan en fazla bir araç olacak şekilde en uygun fiyatlı üç araç.</summary>
    public static List<Arac> Oner(string sehir, IEnumerable<Arac> araclar) =>
        araclar.Where(ProfilGetir(sehir).Uygun).OrderBy(a => a.Fiyat).DistinctBy(a => a.Marka).Take(3).ToList();
}
