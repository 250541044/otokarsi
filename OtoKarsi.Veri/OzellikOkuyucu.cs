using System.Text.RegularExpressions;

namespace OtoKarsi.Veri;

public enum OzellikTuru { Renk, Vites, Yakit, Kasa, Ulke, Arac, Cekis, Hasar, Donanim }

/// <summary>Bir yazıda geçen özellik. Örneğin "kırmızı" sözcüğü Renk ve Kırmızı olur.</summary>
public record Ozellik(OzellikTuru Tur, string Deger);

/// <summary>Yazıdaki renk, vites, yakıt, kasa, donanım, ülke, marka ve modelleri bulur. Küçük yazım hatalarını ve ekleri tanır: "kırmız", "otomatiği".</summary>
public partial class OzellikOkuyucu
{
    /// <param name="Anlam">Olumlu: isteniyor. Olumsuz: istenmiyor. Onemsiz: "fark etmez" gibi.</param>
    public record Bulunan(Ozellik Ozellik, Anlam Anlam);
    public enum Anlam { Olumlu, Olumsuz, Onemsiz }

    private const int EnUzunKalip = 5, EnKisaBenzer = 5;

    private static readonly (string Sozcuk, OzellikTuru Tur, string Deger)[] Sabitler =
    [
        ("kahve rengi", OzellikTuru.Renk, "Kahverengi"), ("gumus rengi", OzellikTuru.Renk, "Gümüş"),
        ("otomatik", OzellikTuru.Vites, "Otomatik"), ("manuel", OzellikTuru.Vites, "Manuel"), ("duz vites", OzellikTuru.Vites, "Manuel"),
        ("benzin", OzellikTuru.Yakit, "Benzin"), ("dizel", OzellikTuru.Yakit, "Dizel"), ("mazot", OzellikTuru.Yakit, "Dizel"),
        ("hibrit", OzellikTuru.Yakit, "Hibrit"), ("hybrid", OzellikTuru.Yakit, "Hibrit"), ("elektrik", OzellikTuru.Yakit, "Elektrikli"),
        ("elektrikli", OzellikTuru.Yakit, "Elektrikli"), ("lpg", OzellikTuru.Yakit, "LPG"),
        ("suv", OzellikTuru.Kasa, "SUV"), ("jip", OzellikTuru.Kasa, "SUV"), ("sedan", OzellikTuru.Kasa, "Sedan"),
        ("hatchback", OzellikTuru.Kasa, "Hatchback"), ("fastback", OzellikTuru.Kasa, "Fastback"), ("mpv", OzellikTuru.Kasa, "MPV"),
        ("station", OzellikTuru.Kasa, "Station wagon"), ("station wagon", OzellikTuru.Kasa, "Station wagon"),
        ("pikap", OzellikTuru.Kasa, "Pikap"), ("pickup", OzellikTuru.Kasa, "Pikap"), ("roadster", OzellikTuru.Kasa, "Roadster"),
        ("spor araba", OzellikTuru.Kasa, "Spor"), ("spor arac", OzellikTuru.Kasa, "Spor"), ("spor otomobil", OzellikTuru.Kasa, "Spor"),
        ("ticari", OzellikTuru.Kasa, "Ticari"),
        ("alman", OzellikTuru.Ulke, "Almanya"), ("amerikan", OzellikTuru.Ulke, "ABD"), ("fransiz", OzellikTuru.Ulke, "Fransa"), ("japon", OzellikTuru.Ulke, "Japonya"),
        ("koreli", OzellikTuru.Ulke, "Güney Kore"), ("kore", OzellikTuru.Ulke, "Güney Kore"), ("italyan", OzellikTuru.Ulke, "İtalya"), ("ingiliz", OzellikTuru.Ulke, "İngiltere"),
        ("ispanyol", OzellikTuru.Ulke, "İspanya"), ("cin mali", OzellikTuru.Ulke, "Çin"), ("cin arabasi", OzellikTuru.Ulke, "Çin"), ("yerli", OzellikTuru.Ulke, "Türkiye"),
        ("vw", OzellikTuru.Arac, "Volkswagen"), ("reno", OzellikTuru.Arac, "Renault"), ("mercedes", OzellikTuru.Arac, "Mercedes-Benz"),
        ("dort ceker", OzellikTuru.Cekis, "4x4"), ("4 ceker", OzellikTuru.Cekis, "4x4"), ("awd", OzellikTuru.Cekis, "4x4"), ("arkadan cekis", OzellikTuru.Cekis, "Arkadan itiş"),
        ("kazasiz", OzellikTuru.Hasar, "Hasarsız"), ("degisenli", OzellikTuru.Hasar, "Değişen parçalı"), ("agir hasarli", OzellikTuru.Hasar, "Ağır hasar kayıtlı"),
        ("cam tavan", OzellikTuru.Donanim, "Sunroof"), ("panoramik tavan", OzellikTuru.Donanim, "Sunroof"), ("kamera", OzellikTuru.Donanim, "Geri görüş kamerası"), ("geri gorus", OzellikTuru.Donanim, "Geri görüş kamerası"),
        ("carplay", OzellikTuru.Donanim, "CarPlay / Android Auto"), ("android auto", OzellikTuru.Donanim, "CarPlay / Android Auto"), ("cruise control", OzellikTuru.Donanim, "Hız sabitleyici"),
        ("koltuk isitma", OzellikTuru.Donanim, "Isıtmalı koltuk"), ("deri doseme", OzellikTuru.Donanim, "Deri koltuk"), ("anahtarsiz", OzellikTuru.Donanim, "Anahtarsız çalıştırma"),
        ("bebek koltugu", OzellikTuru.Donanim, "Çocuk koltuğu"), ("kar lastigi", OzellikTuru.Donanim, "Kış lastiği")
    ];

    // Tek başına yazılınca başka anlama da gelen adlar yalnızca markasıyla birlikte tanınır ("Ferrari Roma", "VW Golf")
    private static readonly HashSet<string> Belirsiz = ["mini", "roma", "han", "born", "spring", "focus", "golf", "polo"];

    private static readonly HashSet<string> Ekler =
        ["a", "e", "i", "u", "ya", "ye", "yi", "yu", "si", "su", "da", "de", "ta", "te", "dan", "den", "tan", "ten", "in", "un", "nin", "nun", "la", "le", "yla", "yle",
         "li", "lu", "lar", "ler", "lari", "leri", "lara", "lere", "renk", "renkli", "rengi", "gi", "ligi"];

    // "benzin masrafı", "elektrikli bagaj" yakıt ya da vites istemek değildir
    private static readonly string[] BaskaAnlam = ["yak", "tuk", "masraf", "para", "gider", "harca", "fiyat", "bagaj", "cam", "koltuk", "klima", "park", "kapi", "far", "fren", "ayna", "bisiklet"];

    private readonly Dictionary<string, List<Ozellik>> _sozluk = [];
    private readonly HashSet<string> _markalar;
    private readonly HashSet<Ozellik> _bilinen = [];

    /// <summary>Kayıtlarda karşılığı olan değerler: renkler, vitesler, yakıtlar, kasalar, ülkeler, markalar ve modeller.</summary>
    public IEnumerable<string> Degerler(OzellikTuru tur) => _bilinen.Where(o => o.Tur == tur).Select(o => o.Deger);

    public OzellikOkuyucu(IEnumerable<Arac> araclar)
    {
        araclar = araclar.ToList();
        _markalar = araclar.Select(a => a.Marka).ToHashSet();
        foreach (var renk in Ilan.Renkler) Ekle(renk, new(OzellikTuru.Renk, renk));
        foreach (var cekis in Ilan.Cekisler) Ekle(cekis, new(OzellikTuru.Cekis, cekis));
        foreach (var hasar in Ilan.HasarDurumlari) Ekle(hasar, new(OzellikTuru.Hasar, hasar));
        foreach (var donanim in Ilan.DonanimSecenekleri) Ekle(donanim, new(OzellikTuru.Donanim, donanim));
        foreach (var (sozcuk, tur, deger) in Sabitler) Ekle(sozcuk, new(tur, deger));
        _bilinen.UnionWith(_sozluk.Values.SelectMany(o => o).Where(o => o.Tur is not (OzellikTuru.Yakit or OzellikTuru.Kasa or OzellikTuru.Ulke or OzellikTuru.Arac))); // ötekiler araç listesinden gelir
        foreach (var a in araclar)
            _bilinen.UnionWith([new(OzellikTuru.Kasa, a.Kasa), new(OzellikTuru.Ulke, a.Ulke), new(OzellikTuru.Arac, a.Marka), new(OzellikTuru.Arac, a.TamAd), .. a.Yakitlar.Select(y => new Ozellik(OzellikTuru.Yakit, y))]);
        foreach (var a in araclar)
        {
            if (!Belirsiz.Contains(Yalin(a.Marka))) Ekle(a.Marka, new(OzellikTuru.Arac, a.Marka));
            Ekle(a.TamAd, new(OzellikTuru.Arac, a.TamAd));
            var model = Yalin(a.Model);
            // "208" ya da "ES" tek başına model sayılmaz, "XC40" ve "Corolla" sayılır
            if (!Belirsiz.Contains(model) && model.Any(char.IsAsciiLetter) && (model.Any(char.IsAsciiDigit) || model.Length >= 4)) Ekle(a.Model, new(OzellikTuru.Arac, a.TamAd));
        }
    }

    private void Ekle(string sozcuk, Ozellik ozellik)
    {
        var liste = _sozluk.TryGetValue(Yalin(sozcuk), out var eski) ? eski : _sozluk[Yalin(sozcuk)] = [];
        if (!liste.Contains(ozellik)) liste.Add(ozellik);
    }

    [GeneratedRegex("[a-z0-9]+|[,.;:!?\n]")]
    private static partial Regex Parca();

    private static string Yalin(string metin) => string.Join(' ', Parca().Matches(AracDeposu.Sadelestir(metin)).Select(p => p.Value).Where(p => char.IsAsciiLetterOrDigit(p[0])));

    public List<Bulunan> Oku(string metin)
    {
        var sozler = Parca().Matches(AracDeposu.Sadelestir(metin)).Select(p => p.Value).ToArray();
        var sonuc = new List<Bulunan>();
        for (var i = 0; i < sozler.Length; i++)
            for (var uzunluk = Math.Min(EnUzunKalip, sozler.Length - i); uzunluk > 0; uzunluk--) // uzun kalıp önce: "yaris cross", "yaris"tan önce
            {
                if (Bul(string.Join(' ', sozler, i, uzunluk)) is not { } bulunan) continue;
                var son = i + uzunluk;
                if (bulunan[0].Tur is not (OzellikTuru.Yakit or OzellikTuru.Vites) || !sozler.Skip(son).Take(2).Any(s => BaskaAnlam.Any(s.StartsWith)))
                    sonuc.AddRange(bulunan.Select(o => new Bulunan(o, AnlamiBul(sozler, son))));
                i = son - 1;
                break;
            }
        return sonuc;
    }

    /// <summary>Tek bir değerin kayıtlardaki karşılığı: "mercedes c serisi" → Mercedes-Benz C-Serisi. Karşılığı yoksa boş döner.</summary>
    public List<Ozellik> Coz(OzellikTuru tur, string deger)
    {
        var tam = _bilinen.Where(o => o.Tur == tur && Yalin(o.Deger) == Yalin(deger)).ToList();
        return tam.Count > 0 ? tam : MarkayiEle(Oku(deger).Select(b => b.Ozellik).Where(o => o.Tur == tur).Distinct().ToList());
    }

    /// <summary>"Mercedes C Serisi" yazılmışsa istenen o modeldir, markanın bütün araçları değil.</summary>
    internal List<Ozellik> MarkayiEle(List<Ozellik> liste) =>
        liste.Where(o => !(o.Tur == OzellikTuru.Arac && _markalar.Contains(o.Deger) && liste.Any(m => m.Tur == o.Tur && m.Deger.StartsWith(o.Deger + " ")))).ToList();

    internal bool YalnizMarka(Ozellik o, string yazilan) => o.Tur == OzellikTuru.Arac && _markalar.Contains(o.Deger) && Yalin(yazilan).Split(' ').Length > Yalin(o.Deger).Split(' ').Length;

    private List<Ozellik>? Bul(string soz)
    {
        if (_sozluk.TryGetValue(soz, out var tam)) return tam;
        for (var kok = soz.Length - 1; kok >= 3; kok--)
            if (Ekler.Contains(soz[kok..]) && _sozluk.TryGetValue(soz[..kok], out var ekli)) return ekli;
        if (soz.StartsWith("otomatig")) return _sozluk["otomatik"];
        if (soz.Length < EnKisaBenzer || soz.Contains(' ') || soz.Any(char.IsAsciiDigit)) return null;
        // Model adları ve ilan ayrıntıları benzetilmez: "süper" bir harf eksik "Superb", "boyası" da "boyalı" değildir
        return _sozluk.Where(s => (s.Value[0].Tur is not (OzellikTuru.Arac or OzellikTuru.Cekis or OzellikTuru.Hasar or OzellikTuru.Donanim) || _markalar.Contains(s.Value[0].Deger)) && s.Key.Length >= EnKisaBenzer && !s.Key.Contains(' ') && s.Key[0] == soz[0] && TekHata(s.Key, soz)).Select(s => s.Value).FirstOrDefault();
    }

    /// <summary>İki sözcük arasında tek harf eksik, fazla, yanlış ya da yer değiştirmiş mi?</summary>
    private static bool TekHata(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1) return false;
        var bas = 0;
        while (bas < a.Length && bas < b.Length && a[bas] == b[bas]) bas++;
        string x = a[bas..], y = b[bas..];
        if (x.Length != y.Length) return x.Length > y.Length ? x[1..] == y : y[1..] == x;
        return x.Length < 2 || x[1..] == y[1..] || (x[0] == y[1] && x[1] == y[0] && x[2..] == y[2..]);
    }

    private static Anlam AnlamiBul(string[] sozler, int yer)
    {
        for (var i = yer; i < Math.Min(sozler.Length, yer + 5) && char.IsAsciiLetterOrDigit(sozler[i][0]); i++)
        {
            var (s, sonraki) = (sozler[i], i + 1 < sozler.Length ? sozler[i + 1] : "");
            if (s is "farketmez" or "onemsiz" || (s == "fark" && sonraki.StartsWith("et")) || (s is "onemli" or "sart" && sonraki == "degil")) return Anlam.Onemsiz;
            if (s is "olmasin" or "olmaz" or "olmayan" or "haric" or "degil" or "disinda" or "disindaki" || s.StartsWith("istem") || s.StartsWith("sevm")) return Anlam.Olumsuz;
            if (s is "olsun" or "olabilir" or "olur" or "lazim" or "sart" or "ama" or "fakat" || s.StartsWith("istiyor") || s.StartsWith("ariyor") || s.StartsWith("tercih")) break;
        }
        return Anlam.Olumlu;
    }
}
