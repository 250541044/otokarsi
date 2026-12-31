namespace OtoKarsi.Veri;

/// <summary>Puan verilirken bakılan bilgiler.</summary>
/// <param name="GunlukKiralar">Karşılaştırılan araçların ilanlardaki en düşük günlük kirası. Birinin bile ilanı yoksa boştur, o zaman araç değerine bakılır.</param>
public record OlcutBilgisi(AracDeposu Araclar, IReadOnlyDictionary<int, decimal> GunlukKiralar)
{
    /// <summary>Seçilenlerin hepsinin ilanı varsa kiralarıyla, yoksa kirasız.</summary>
    public static OlcutBilgisi Hazirla(IReadOnlyList<Arac> secilenler, AracDeposu araclar, IReadOnlyDictionary<int, ModelIlanlari>? ilanlar) =>
        new(araclar, ilanlar is not null && secilenler.All(a => ilanlar.ContainsKey(a.Id)) ? secilenler.ToDictionary(a => a.Id, a => ilanlar[a.Id].EnDusuk) : new Dictionary<int, decimal>());
}

/// <summary>Bir aracın tek bir yönden puanı (0-100). Her yön kendi puanını ve gerekçesini kendisi hesaplar.</summary>
public abstract class Olcut(string ad)
{
    public string Ad { get; } = ad;

    public abstract int Puan(Arac arac, OlcutBilgisi bilgi);

    /// <summary>Aracın bu yönden neden önde olduğunu anlatan kısa cümle.</summary>
    public abstract string Neden(Arac arac, IReadOnlyList<Arac> digerleri, OlcutBilgisi bilgi);

    /// <summary>Listedeki modellerin yüzde kaçında değer bundan küçük (eşitlerin yarısı sayılır).</summary>
    protected static double Yuzde(AracDeposu araclar, Func<Arac, double> deger, Arac arac)
    {
        var bu = deger(arac);
        var kucuk = araclar.Hepsi.Count(a => deger(a) < bu);
        var esit = araclar.Hepsi.Count(a => deger(a) == bu);
        return 100.0 * (kucuk + esit / 2.0) / Math.Max(1, araclar.Hepsi.Count);
    }
}

/// <summary>İlanlardaki günlük kira. İlanı olmayan araç varsa değeri düşük olanın kirası da düşük sayılır.</summary>
public class FiyatOlcutu() : Olcut("Uygun kira")
{
    public override int Puan(Arac arac, OlcutBilgisi bilgi) => bilgi.GunlukKiralar.TryGetValue(arac.Id, out var kira)
        ? (int)Math.Round(100 * bilgi.GunlukKiralar.Values.Min() / kira) : (int)Math.Round(100 - Yuzde(bilgi.Araclar, a => (double)a.Fiyat, arac));

    public override string Neden(Arac arac, IReadOnlyList<Arac> digerleri, OlcutBilgisi bilgi) => bilgi.GunlukKiralar.TryGetValue(arac.Id, out var kira)
        ? $"Günlük kirası ₺ {digerleri.Min(d => bilgi.GunlukKiralar[d.Id]) - kira:N0} daha ucuz"
        : $"Araç değeri ₺ {digerleri.Min(d => d.Fiyat) - arac.Fiyat:N0} daha düşük, kirası genelde daha uygun olur";
}

public class PerformansOlcutu() : Olcut("Performans")
{
    public override int Puan(Arac arac, OlcutBilgisi bilgi) =>
        (int)Math.Round((Yuzde(bilgi.Araclar, a => a.Beygir, arac) + 100 - Yuzde(bilgi.Araclar, a => a.SifirYuz, arac)) / 2);

    public override string Neden(Arac arac, IReadOnlyList<Arac> digerleri, OlcutBilgisi bilgi) =>
        $"Performansı daha iyi: {arac.Beygir:N0} hp, 0-100 {arac.SifirYuz:N1} sn";
}

public class YakitOlcutu() : Olcut("Yakıt gideri")
{
    public override int Puan(Arac arac, OlcutBilgisi bilgi) => arac.Yakitlar.Count == 0 ? 0 : arac.Yakitlar.Max(YakitPuani);

    public override string Neden(Arac arac, IReadOnlyList<Arac> digerleri, OlcutBilgisi bilgi) =>
        $"{arac.Yakitlar.MaxBy(YakitPuani)}{(arac.Yakitlar.Count > 1 ? " seçeneği var" : "")}, yakıt gideri genelde daha düşük olur";

    private static int YakitPuani(string yakit) => yakit switch
    {
        "Elektrikli" => 95, "Plug-in hibrit" => 85, "Hibrit" => 75, "LPG" => 65, "Dizel" => 55, _ => 35
    };
}

/// <summary>Kasa tipine göre genel değerlendirme; tek tek modellerin ölçüsü değildir.</summary>
public abstract class KasaOlcutu(string ad, string neden, IReadOnlyDictionary<string, int> puanlar) : Olcut(ad)
{
    public override int Puan(Arac arac, OlcutBilgisi bilgi) => puanlar.GetValueOrDefault(arac.Kasa, 50);
    public override string Neden(Arac arac, IReadOnlyList<Arac> digerleri, OlcutBilgisi bilgi) => $"{arac.Kasa} kasa {neden}";
}

public class AileOlcutu() : KasaOlcutu("Aile", "ailece kullanıma daha uygun", new Dictionary<string, int>
{
    ["MPV"] = 95, ["Station wagon"] = 90, ["SUV"] = 85, ["Sedan"] = 75, ["Fastback"] = 65, ["Ticari"] = 60,
    ["Hatchback"] = 55, ["Pikap"] = 50, ["Spor"] = 20, ["Roadster"] = 10
});

public class SehirOlcutu() : KasaOlcutu("Şehir içi", "şehirde park ve dar sokak için daha rahat", new Dictionary<string, int>
{
    ["Hatchback"] = 90, ["Sedan"] = 70, ["Fastback"] = 65, ["Roadster"] = 65, ["SUV"] = 60, ["Station wagon"] = 55,
    ["Spor"] = 50, ["MPV"] = 50, ["Ticari"] = 40, ["Pikap"] = 30
});

public record AracPuani(Arac Arac, int Puan);

/// <summary>Karşılaştırılan araçlardan hangisinin önerildiği ve nedenleri.</summary>
public class Tavsiye
{
    public static readonly IReadOnlyList<Olcut> Olcutler = [new FiyatOlcutu(), new YakitOlcutu(), new AileOlcutu(), new SehirOlcutu(), new PerformansOlcutu()];

    private const int YakinPuan = 3;

    /// <summary>En yüksek puanlıdan başlayarak bütün araçlar.</summary>
    public IReadOnlyList<AracPuani> Siralama { get; }
    public Arac Onerilen => Siralama[0].Arac;
    /// <summary>İlk iki aracın puanı birbirine çok yakın.</summary>
    public bool AzFarkla { get; }
    public IReadOnlyList<string> Nedenler { get; }
    /// <summary>Önerilmeyen araçların önerilenden iyi olduğu yönler.</summary>
    public IReadOnlyList<(Arac Arac, string? Yon, string? Neden)> Digerleri { get; }

    /// <param name="onemli">Sıralamayı belirleyen yön; eşitlikte bütün yönlerin ortalamasına bakılır. Verilmezse yalnızca ortalama kullanılır.</param>
    public Tavsiye(IReadOnlyList<Arac> secilenler, OlcutBilgisi bilgi, Olcut? onemli = null)
    {
        if (secilenler.Count < 2) throw new ArgumentException("Öneri için en az iki araç gerekir.", nameof(secilenler));

        var puanlar = secilenler.ToDictionary(a => a, a => Olcutler.ToDictionary(o => o, o => o.Puan(a, bilgi)));
        int Ortalama(Arac a) => (int)Math.Round(puanlar[a].Values.Average());
        Siralama = secilenler
            .Select(a => new AracPuani(a, onemli is null ? Ortalama(a) : puanlar[a][onemli]))
            .OrderByDescending(p => p.Puan).ThenByDescending(p => Ortalama(p.Arac)).ThenBy(p => p.Arac.Fiyat).ToList();
        AzFarkla = Siralama[0].Puan - Siralama[1].Puan <= YakinPuan;

        var digerleri = Siralama.Skip(1).Select(p => p.Arac).ToList();
        int Fark(Arac a, IEnumerable<Arac> rakipler, Olcut o) => puanlar[a][o] - rakipler.Max(r => puanlar[r][o]);
        Nedenler = Olcutler.Where(o => Fark(Onerilen, digerleri, o) > 0)
            .OrderByDescending(o => o == onemli).ThenByDescending(o => Fark(Onerilen, digerleri, o)).Take(3)
            .Select(o => o.Neden(Onerilen, digerleri, bilgi)).ToList();
        Digerleri = digerleri.Select(a =>
        {
            var guclu = Olcutler.MaxBy(o => Fark(a, [Onerilen], o))!;
            return Fark(a, [Onerilen], guclu) > 0 ? (a, guclu.Ad, guclu.Neden(a, [Onerilen], bilgi)) : (a, (string?)null, (string?)null);
        }).ToList();
    }
}
