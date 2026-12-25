using System.Globalization;
using System.Text.RegularExpressions;

namespace OtoKarsi.Veri;

/// <summary>Yapay zekânın kullanıcının yazısından çıkardığı bir şart. Ozellik, OzellikTuru adlarından biridir.</summary>
public record OkunanSart(string Ozellik, string Deger, bool Istenmiyor = false);

/// <summary>Yapay zekânın kullanıcının yazısından anladıkları. Program bunları kayıtlardaki değerlerle eşleştirmeden kullanmaz.</summary>
public record OkunanIstek
{
    public IReadOnlyList<OkunanSart> Sartlar { get; init; } = [];
    /// <summary>İstenen ama kayıtlarda tutulmayan bilgiler: "7 kişilik", "sunroof"</summary>
    public IReadOnlyList<string> Bakilamayan { get; init; } = [];
    public decimal? YilEnAz { get; init; }
    public decimal? YilEnCok { get; init; }
    public decimal? KmEnCok { get; init; }
    public decimal? ButceEnCok { get; init; }
    public decimal? BeygirEnAz { get; init; }
    public decimal? MenzilEnAz { get; init; }
    public decimal? HizlanmaEnCok { get; init; }
    public string? Sehir { get; init; }
    public string? Tur { get; init; }
}

/// <summary>Kullanıcının yazısındaki kesin şartlar. Bunları yapay zekâ değil program, kayıtlara bakarak denetler.</summary>
public partial class OneriSartlari
{
    private const int EnAzKilometre = 1000; // "günde 50 km yol yapıyorum" bir kilometre sınırı değildir

    private static readonly Dictionary<OzellikTuru, string> TurAdlari = new()
    {
        [OzellikTuru.Renk] = "Renk", [OzellikTuru.Vites] = "Vites", [OzellikTuru.Yakit] = "Yakıt", [OzellikTuru.Kasa] = "Kasa",
        [OzellikTuru.Ulke] = "Markanın ülkesi", [OzellikTuru.Arac] = "Araç"
    };

    private static readonly Dictionary<string, string> UlkeSifatlari = new()
    {
        ["ABD"] = "Amerikan", ["Almanya"] = "Alman", ["Fransa"] = "Fransız", ["Güney Kore"] = "Kore", ["Japonya"] = "Japon", ["Romanya"] = "Rumen", ["Türkiye"] = "Türk",
        ["Çekya"] = "Çek", ["İngiltere"] = "İngiliz", ["İspanya"] = "İspanyol", ["İtalya"] = "İtalyan"
    };
    private const int EnCokBakilamayan = 4, EnUzunBakilamayan = 40;

    private readonly List<Ozellik> _istenen, _istenmeyen;

    public int? YilEnAz { get; }
    public int? YilEnCok { get; }
    public int? KmEnCok { get; }
    /// <summary>Yazıda geçen bütçe. Bütçe kutusu doluysa o geçerlidir.</summary>
    public decimal? Butce { get; }
    public int? BeygirEnAz { get; }
    public int? MenzilEnAz { get; }
    public double? HizlanmaEnCok { get; }
    /// <summary>Yazıda geçen şehir ve ilan türü. Seçim kutularının yerine geçmez.</summary>
    public string? Sehir { get; }
    public IlanTuru? Tur { get; }
    /// <summary>Kayıtlarda karşılığı olmadığı için denetlenemeyen istekler.</summary>
    public IReadOnlyList<string> Bakilamayan { get; } = [];

    /// <summary>Yapay zekânın okuduğu istekten. Kayıtlarda karşılığı olmayan değer şart sayılmaz.</summary>
    public OneriSartlari(OkunanIstek okunan, OzellikOkuyucu okuyucu)
    {
        _istenen = []; _istenmeyen = [];
        var bakilamayan = okunan.Bakilamayan.ToList();
        foreach (var s in okunan.Sartlar)
        {
            if (!Enum.TryParse<OzellikTuru>(s.Ozellik, out var tur)) continue;
            var karsiligi = okuyucu.Coz(tur, s.Deger);
            if (karsiligi.Count == 0 || karsiligi.Any(o => okuyucu.YalnizMarka(o, s.Deger))) bakilamayan.Add(s.Deger); // "Fiat Linea": marka var, model yok
            (s.Istenmiyor ? _istenmeyen : _istenen).AddRange(karsiligi);
        }
        _istenen = okuyucu.MarkayiEle(_istenen.Distinct().ToList());
        _istenmeyen = _istenmeyen.Distinct().Except(_istenen).ToList();
        Bakilamayan = bakilamayan.Select(b => b.ReplaceLineEndings(" ").Trim()).Where(b => b.Length is > 1 and <= EnUzunBakilamayan).Distinct(StringComparer.OrdinalIgnoreCase).Take(EnCokBakilamayan).ToList();

        static int? Tam(decimal? sayi, int enAz, int enCok) => sayi is { } s && s >= enAz && s <= enCok ? (int)s : null;
        YilEnAz = Tam(okunan.YilEnAz, Ilan.EnEskiYil, DateTime.Now.Year + 1);
        YilEnCok = Tam(okunan.YilEnCok, Ilan.EnEskiYil, DateTime.Now.Year + 1);
        if (YilEnAz > YilEnCok) YilEnAz = YilEnCok = null;
        KmEnCok = Tam(okunan.KmEnCok, 0, int.MaxValue);
        BeygirEnAz = Tam(okunan.BeygirEnAz, 1, 5000);
        MenzilEnAz = Tam(okunan.MenzilEnAz, 1, 5000);
        HizlanmaEnCok = okunan.HizlanmaEnCok is > 1 and < 60 and var hiz ? (double)hiz : null;
        Butce = okunan.ButceEnCok is > 0 and var butce ? butce : null;
        Sehir = Iller.Hepsi.FirstOrDefault(i => AracDeposu.Sadelestir(i) == AracDeposu.Sadelestir(okunan.Sehir ?? ""));
        Tur = okunan.Tur switch { "Kiralik" => IlanTuru.Kiralik, "Satilik" => IlanTuru.Satilik, _ => null };
    }

    /// <summary>Yapay zekâya ulaşılamadığında: programın kendi sözcük listesiyle okur.</summary>
    public OneriSartlari(string ihtiyac, OzellikOkuyucu okuyucu)
    {
        var bulunan = okuyucu.Oku(ihtiyac);
        _istenen = okuyucu.MarkayiEle(bulunan.Where(b => b.Anlam == OzellikOkuyucu.Anlam.Olumlu).Select(b => b.Ozellik).Distinct().ToList());
        _istenmeyen = bulunan.Where(b => b.Anlam == OzellikOkuyucu.Anlam.Olumsuz).Select(b => b.Ozellik).Distinct().Except(_istenen).ToList();

        var metin = AracDeposu.Sadelestir(ihtiyac);
        foreach (Match m in Para().Matches(metin)) Butce ??= SayiYap(m);
        foreach (Match m in Kilometre().Matches(metin))
            if ((m.Groups["once"].Success || m.Groups["sonra"].Success) && SayiYap(m) is >= EnAzKilometre and <= int.MaxValue and var km) KmEnCok ??= (int)km;
        foreach (Match m in Yil().Matches(metin))
        {
            var yil = int.Parse(m.Groups["yil"].Value);
            if (m.Groups["enaz"].Success || m.Groups["ust"].Success) YilEnAz ??= yil;
            else if (m.Groups["alt"].Success) YilEnCok ??= yil;
            else if (m.Groups["model"].Success) (YilEnAz, YilEnCok) = (YilEnAz ?? yil, YilEnCok ?? yil);
        }
    }

    [GeneratedRegex(@"(?<sayi>\d+(?:[.,]\d+)*)\s*(?<kat>bin|milyon)?\s*(?:tl|lira|₺)(?!\w*\s*(?:ve\s*)?(?:ust|fazla))")]
    private static partial Regex Para();
    [GeneratedRegex(@"(?<once>(?:en fazla|en cok|maksimum|max)\s+)?(?<sayi>\d+(?:[.,]\d+)*)\s*(?<kat>bin)?\s*(?:km|kilometre)\b(?<sonra>\W*\w{0,4}\s*(?:alt|asag|gecme|asma|dusuk|den az|dan az|az ))?")]
    private static partial Regex Kilometre();
    [GeneratedRegex(@"(?<enaz>en az\s+)?\b(?<yil>(?:19[89]|20[0-4])\d)\b(?!\s*(?:tl|lira|km))\W*(?<model>model\w*)?\W*(?:(?:ve|ya da|veya|den|dan)\s*)?(?:(?<ust>ust|sonra|yeni|daha yeni|yukar|eski olmasin)|(?<alt>alt|once|eski))?")]
    private static partial Regex Yil();

    private static decimal SayiYap(Match m)
    {
        var (sayi, kat) = (m.Groups["sayi"].Value, m.Groups["kat"].Value);
        // "1.500.000" binlik, "1,5 milyon" ve "1.5 milyon" ondalıktır
        var parcalar = sayi.Split('.', ',');
        var binlik = parcalar.Length > 1 && parcalar.Skip(1).All(p => p.Length == 3) && kat == "";
        if (!decimal.TryParse(binlik ? string.Concat(parcalar) : sayi.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var deger)) return decimal.MaxValue;
        try { return deger * (kat switch { "bin" => 1_000m, "milyon" => 1_000_000m, _ => 1m }); }
        catch (OverflowException) { return decimal.MaxValue; }
    }

    public bool Var => _istenen.Count + _istenmeyen.Count > 0 || YilEnAz is not null || YilEnCok is not null || KmEnCok is not null
        || BeygirEnAz is not null || MenzilEnAz is not null || HizlanmaEnCok is not null;

    /// <summary>Ekranda gösterilen özet: "kırmızı, otomatik, beyaz olmasın"</summary>
    public override string ToString()
    {
        var sartlar = _istenen.GroupBy(o => o.Tur).Select(g => string.Join(" ya da ", g.Select(Yaz).Distinct()))
            .Concat(_istenmeyen.Select(o => $"{Yaz(o)} olmasın")).ToList();
        if (YilEnAz is { } enAz && YilEnCok == enAz) sartlar.Add($"{enAz} model");
        else
        {
            if (YilEnAz is not null) sartlar.Add($"en az {YilEnAz} model");
            if (YilEnCok is not null) sartlar.Add($"en çok {YilEnCok} model");
        }
        if (KmEnCok is not null) sartlar.Add($"en çok {KmEnCok:N0} km");
        if (BeygirEnAz is not null) sartlar.Add($"en az {BeygirEnAz} hp");
        if (MenzilEnAz is not null) sartlar.Add($"en az {MenzilEnAz} km elektrikli menzil");
        if (HizlanmaEnCok is not null) sartlar.Add($"0-100 en çok {HizlanmaEnCok} sn");
        return string.Join(", ", sartlar);
    }

    internal static string Yaz(Ozellik o) => o.Tur == OzellikTuru.Ulke ? $"{UlkeSifatlari.GetValueOrDefault(o.Deger, o.Deger)} markası" : o.Tur == OzellikTuru.Arac || o.Deger is "SUV" or "MPV" or "LPG" ? o.Deger : o.Deger.ToLower(CultureInfo.GetCultureInfo("tr-TR"));

    /// <summary>Aracın uymadığı şartlar. Katalog modelinde bilinmeyenler (renk, vites, yıl, km) ayrı döner.</summary>
    public (List<string> Uymayan, List<string> Bilinmeyen) Denetle(Arac arac, Ilan? ilan)
    {
        List<string> uymayan = [], bilinmeyen = [];
        foreach (var tur in _istenen.Concat(_istenmeyen).Select(o => o.Tur).Distinct())
        {
            var (iste, isteme) = (_istenen.Where(o => o.Tur == tur).ToList(), _istenmeyen.Where(o => o.Tur == tur).ToList());
            var ad = TurAdlari[tur];
            if (ilan is null && tur is (OzellikTuru.Renk or OzellikTuru.Vites)) { bilinmeyen.Add(ad); continue; }
            var deger = DegerYaz(tur, arac, ilan);
            if (iste.Count > 0 && !iste.Any(o => Tasiyor(o, arac, ilan))) uymayan.Add($"{ad}: {deger}, sen {string.Join(" ya da ", iste.Select(Yaz).Distinct())} istedin");
            else if (isteme.Any(o => Tasiyor(o, arac, ilan))) uymayan.Add($"{ad}: {deger}, bunu istememiştin");
        }
        if (YilEnAz is not null || YilEnCok is not null)
        {
            if (ilan is null) bilinmeyen.Add("Yıl");
            else if (ilan.Yil < YilEnAz || ilan.Yil > YilEnCok) uymayan.Add($"Yıl: {ilan.Yil}");
        }
        if (KmEnCok is not null)
        {
            if (ilan is null) bilinmeyen.Add("Kilometre");
            else if (ilan.Kilometre > KmEnCok) uymayan.Add($"Kilometre: {ilan.Kilometre:N0}");
        }
        if (arac.Beygir < BeygirEnAz) uymayan.Add($"Güç: {arac.Beygir} hp");
        if (arac.Menzil < MenzilEnAz) uymayan.Add(arac.Menzil == 0 ? "Elektrikli değil" : $"Elektrikli menzil: {arac.Menzil} km");
        if (arac.SifirYuz > HizlanmaEnCok) uymayan.Add($"0-100: {arac.SifirYuz} sn");
        return (uymayan, bilinmeyen);
    }

    /// <summary>Araç bu özelliği kayda göre taşıyor mu? Katalog modelinin rengi ve vitesi bilinmez, taşımıyor sayılır.</summary>
    internal static bool Tasiyor(Ozellik o, Arac arac, Ilan? ilan) => o.Tur switch
    {
        OzellikTuru.Renk => ilan?.Renk == o.Deger,
        OzellikTuru.Vites => ilan?.Vites.ToString() == o.Deger,
        OzellikTuru.Yakit => (ilan is null ? arac.Yakitlar : [ilan.Yakit]).Any(y => y == o.Deger || (o.Deger == "Hibrit" && y.EndsWith("hibrit"))),
        OzellikTuru.Kasa => arac.Kasa == o.Deger,
        OzellikTuru.Ulke => arac.Ulke == o.Deger,
        _ => arac.Marka == o.Deger || arac.TamAd == o.Deger
    };

    private static string DegerYaz(OzellikTuru tur, Arac arac, Ilan? ilan) => tur switch
    {
        OzellikTuru.Renk => ilan!.Renk.ToLower(CultureInfo.GetCultureInfo("tr-TR")),
        OzellikTuru.Vites => ilan!.Vites.ToString().ToLowerInvariant(),
        OzellikTuru.Yakit => (ilan?.Yakit ?? arac.YakitMetni) is "LPG" ? "LPG" : (ilan?.Yakit ?? arac.YakitMetni).ToLower(CultureInfo.GetCultureInfo("tr-TR")),
        OzellikTuru.Kasa => arac.Kasa,
        OzellikTuru.Ulke => arac.Ulke,
        _ => arac.TamAd
    };
}
