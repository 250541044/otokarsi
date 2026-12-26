namespace OtoKarsi.Veri;

public record KasaPuani(string Kasa, int Puan)
{
    public const int EnCok = 5;
    public string Durum => Puan >= 4 ? "Çok uygun" : Puan >= 2 ? "Uygun" : "Daha az uygun";
}

public record AranacakOzellik(string Ad, string Neden);

/// <summary>
/// Bir ilde ne tarz aracın işe yarayacağını söyler; model adı vermez.
/// Her kural ilin iklimine ya da yollarına bakar, kasa tiplerine puan verir ve gerekirse aranacak bir özellik ekler.
/// </summary>
public class AracTipiOnerisi
{
    private record Kural(Func<SehirIklimi, bool> Gecerli, int Suv = 0, int Sedan = 0, int Hatchback = 0, int StationWagon = 0,
        string Ozellik = "", Func<SehirIklimi, string>? Neden = null);

    // İl merkezine giden yolları dağlık ve virajlı olan iller
    private static readonly HashSet<string> Daglik =
    [
        "Ağrı", "Ardahan", "Artvin", "Bayburt", "Bingöl", "Bitlis", "Bolu", "Erzincan", "Erzurum", "Giresun", "Gümüşhane", "Hakkâri",
        "Karabük", "Kars", "Kastamonu", "Ordu", "Rize", "Sivas", "Şırnak", "Trabzon", "Tunceli", "Van"
    ];

    // Şehirler arası yolları düz ve uzun olan iller
    private static readonly HashSet<string> Ova =
        ["Adana", "Aksaray", "Ankara", "Edirne", "Eskişehir", "Karaman", "Kırklareli", "Kırşehir", "Konya", "Şanlıurfa", "Tekirdağ"];

    private static readonly Kural[] Kurallar =
    [
        new(_ => true, Suv: 1, Sedan: 2, Hatchback: 2, StationWagon: 1),
        new(s => s.Iklim == Iklim.BuyukSehir, Suv: -1, Hatchback: 3, Ozellik: "Otomatik vites ve park sensörü", Neden: _ => "Trafik yoğun, park yeri dar"),
        new(s => s.DonGunu >= 60, Suv: 2, Hatchback: -1, Ozellik: "Kış lastiği ve dört çeker", Neden: s => $"Yılda {s.DonGunu} gün don oluyor"),
        new(s => s.DonGunu is >= 20 and < 60, Ozellik: "Kış lastiği", Neden: s => $"Yılda {s.DonGunu} gün don oluyor"),
        new(s => Daglik.Contains(s.Ad), Suv: 2, Hatchback: -1, Ozellik: "Yerden yüksek gövde ve güçlü motor", Neden: _ => "Yolları dağlık ve virajlı"),
        new(s => s.YagisliGun >= 110, Suv: 2, Ozellik: "Sis farı ve yağmur sensörü", Neden: s => $"Yılda {s.YagisliGun} gün yağış var"),
        new(s => s.SicakGun >= 60, Sedan: 1, Ozellik: "Güçlü klima", Neden: s => $"Yılda {s.SicakGun} gün sıcaklık 30 dereceyi geçiyor"),
        new(s => s.SicakGun >= 100, Ozellik: "Açık renk gövde", Neden: _ => "Güneşte daha az ısınır"),
        new(s => Ova.Contains(s.Ad), Sedan: 1, StationWagon: 2, Ozellik: "Hız sabitleyici", Neden: _ => "Şehirler arası yollar düz ve uzun")
    ];

    public string Sehir { get; }

    /// <summary>En uygundan başlayarak kasa tipleri.</summary>
    public IReadOnlyList<KasaPuani> Kasalar { get; }

    public IReadOnlyList<AranacakOzellik> Ozellikler { get; }
    public string Yakit { get; }
    public string YakitNedeni { get; }

    public AracTipiOnerisi(SehirIklimi sehir)
    {
        Sehir = sehir.Ad;
        var gecerli = Kurallar.Where(k => k.Gecerli(sehir)).ToList();
        Kasalar = new[] { Puanla("SUV", k => k.Suv), Puanla("Sedan", k => k.Sedan), Puanla("Hatchback", k => k.Hatchback), Puanla("Station wagon", k => k.StationWagon) }
            .OrderByDescending(k => k.Puan).ToList();
        Ozellikler = gecerli.Where(k => k.Ozellik != "").Select(k => new AranacakOzellik(k.Ozellik, k.Neden!(sehir))).ToList();
        (Yakit, YakitNedeni) = sehir switch
        {
            { Iklim: Iklim.BuyukSehir } => ("Hibrit ya da elektrikli", "Dur-kalk trafikte az yakar"),
            { DonGunu: >= 80 } => ("Dizel ya da hibrit", "Uzun soğukta elektrikli aracın menzili düşer"),
            { SicakGun: >= 100 } => ("Hibrit ya da benzinli", "Klima çok çalışır, hibrit yakıttan kazandırır"),
            _ => ("Hibrit, benzinli ya da dizel", "İklim yakıt seçimini zorlamıyor, yıllık kilometrene göre seç")
        };

        KasaPuani Puanla(string kasa, Func<Kural, int> puan) => new(kasa, Math.Clamp(gecerli.Sum(puan), 1, KasaPuani.EnCok));
    }

    public string Ozet => $"{Sehir} için en uygun kasa: {string.Join(" ya da ", Kasalar.Where(k => k.Puan == Kasalar[0].Puan).Select((k, i) => i == 0 ? k.Kasa : k.Kasa.ToLowerInvariant()))}";
}
