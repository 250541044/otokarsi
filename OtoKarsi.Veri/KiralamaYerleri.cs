using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace OtoKarsi.Veri;

/// <summary>Dünya üzerindeki bir nokta.</summary>
public readonly record struct Konum(double Enlem, double Boylam)
{
    /// <summary>Tarayıcıda buraya yol tarifi açan adres.</summary>
    public string YolTarifi => string.Create(CultureInfo.InvariantCulture, $"https://www.google.com/maps/dir/?api=1&destination={Enlem:0.######},{Boylam:0.######}");

    /// <summary>İki nokta arasındaki kuş uçuşu uzaklık, metre. Kısa mesafeler için yeterince doğrudur.</summary>
    public double Uzaklik(Konum b)
    {
        var y = (b.Enlem - Enlem) * 111_320;
        var x = (b.Boylam - Boylam) * 111_320 * Math.Cos(Enlem * Math.PI / 180);
        return Math.Sqrt(x * x + y * y);
    }
}

/// <summary>Haritada gösterilen araç kiralama yeri. Bilinmeyen bilgi null'dır.</summary>
public record KiralamaYeri(string Ad, Konum Konum, string Il, string? Adres = null, string? Telefon = null, string? Saatler = null, string? Site = null)
{
    /// <summary>otokarşı'ya kayıtlı kurumsa numarası, OpenStreetMap'ten gelen yerde null.</summary>
    public int? KurumId { get; init; }
    public int IlanSayisi { get; init; }

    public bool Kayitli => KurumId is not null;
    public string YerMetni => Adres is null ? Il : $"{Il} · {Adres}";

    public static KiralamaYeri KurumdanYap(KurumHesabi kurum, int ilanSayisi) =>
        new(kurum.Unvan, kurum.Konum!.Value, SehirRehberi.IlBul(kurum.Konum.Value) ?? kurum.Sehir, Telefon: kurum.Telefon) { KurumId = kurum.Id, IlanSayisi = ilanSayisi };
}

/// <param name="Alindi">Listenin OpenStreetMap'ten alındığı an (UTC).</param>
public record YerListesi(DateTime Alindi, IReadOnlyList<KiralamaYeri> Yerler);

public interface IKiralamaYerleri
{
    /// <summary>Bu bilgisayarda saklanan liste. Hiç alınmamışsa null.</summary>
    YerListesi? Kayitli();
    /// <summary>Listeyi internetten alır ve saklar. Alınamazsa null döner, eski liste olduğu gibi kalır.</summary>
    Task<YerListesi?> Indir();
}

/// <summary>OpenStreetMap'teki rent a car yerleri. Bütün Türkiye tek istekte alınır, kişisel bilgi gönderilmez.</summary>
public partial class OsmYerleri(Func<IAyarKayitlari> ayarlar) : IKiralamaYerleri
{
    /// <summary>Bundan eski liste sayfa açılınca yenilenir.</summary>
    public static readonly TimeSpan Gecerlilik = TimeSpan.FromDays(7);

    private const string Ayar = "kiralamaYerleri";
    // Servis yarım cevap verirse eldeki liste bozulmasın
    private const int EnAzYer = 100;
    private const string Sorgu = """[out:json][timeout:25];area["ISO3166-1"="TR"][admin_level=2]->.t;nwr["amenity"="car_rental"](area.t);out center tags;""";
    private static readonly string[] Sunucular = ["https://overpass-api.de/api/interpreter", "https://overpass.kumi.systems/api/interpreter"];
    private static readonly HttpClient Istemci = IstemciYap();

    public YerListesi? Kayitli()
    {
        try { return ayarlar().Oku(Ayar) is { } metin ? JsonSerializer.Deserialize<YerListesi>(metin) : null; }
        catch (JsonException) { return null; }
    }

    public async Task<YerListesi?> Indir()
    {
        foreach (var sunucu in Sunucular)
        {
            try
            {
                using var cevap = await Istemci.PostAsync(sunucu, new FormUrlEncodedContent([new("data", Sorgu)])).ConfigureAwait(false);
                cevap.EnsureSuccessStatusCode();
                var yerler = Coz(await cevap.Content.ReadAsStringAsync().ConfigureAwait(false));
                if (yerler.Count < EnAzYer) continue;
                var liste = new YerListesi(DateTime.UtcNow, yerler);
                ayarlar().Yaz(Ayar, JsonSerializer.Serialize(liste));
                return liste;
            }
            catch (Exception hata) when (hata is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException) { }
        }
        return null;
    }

    /// <summary>Servisin cevabını okur. Adı yazılmamış yerler ve iki kez girilmiş kayıtlar alınmaz.</summary>
    public static List<KiralamaYeri> Coz(string json)
    {
        using var belge = JsonDocument.Parse(json);
        var yerler = new List<KiralamaYeri>();
        foreach (var kayit in belge.RootElement.GetProperty("elements").EnumerateArray())
        {
            if (!kayit.TryGetProperty("tags", out var etiketler)) continue;
            string? E(params string[] adlar) => adlar.Select(a => etiketler.TryGetProperty(a, out var d) ? d.GetString()?.Trim() : null).FirstOrDefault(d => !string.IsNullOrEmpty(d));

            var yer = kayit.TryGetProperty("center", out var merkez) ? merkez : kayit; // bina olarak çizilenlerin ortası
            var konum = new Konum(yer.GetProperty("lat").GetDouble(), yer.GetProperty("lon").GetDouble());
            if (E("name:tr", "name") is not { } ad || SehirRehberi.IlBul(konum) is not { } il) continue;
            yerler.Add(new KiralamaYeri(ad, konum, il, Adres(E("addr:street"), E("addr:housenumber"), E("addr:neighbourhood"), E("addr:district"), E("addr:city"), il),
                Telefon(E("phone", "contact:phone", "mobile", "contact:mobile")), Saatler(E("opening_hours")), Site(E("website", "contact:website"))));
        }
        return yerler.GroupBy(y => AracDeposu.Sadelestir(y.Ad)).SelectMany(Ayikla).OrderBy(y => y.Ad, StringComparer.Create(Turkce, true)).ToList();
    }

    /// <summary>Aynı adlı ve 150 metreden yakın kayıtlardan bilgisi en çok olan kalır. Uzaktakiler şubedir.</summary>
    private static List<KiralamaYeri> Ayikla(IEnumerable<KiralamaYeri> ayniAdlilar)
    {
        var kalan = new List<KiralamaYeri>();
        foreach (var yer in ayniAdlilar.OrderByDescending(y => new[] { y.Adres, y.Telefon, y.Saatler, y.Site }.Count(b => b is not null)))
            if (kalan.All(k => k.Konum.Uzaklik(yer.Konum) > 150)) kalan.Add(yer);
        return kalan;
    }

    private static string? Adres(string? sokak, string? no, string? mahalle, string? ilce, string? sehir, string il)
    {
        // İl zaten ayrıca yazıldığı için "Yenişehir/Diyarbakır" yerine "Yenişehir" kalır
        var bolge = new[] { ilce, sehir }.SelectMany(p => p?.Split(['/', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [])
            .Where(p => AracDeposu.Sadelestir(p) is var sade && sade != AracDeposu.Sadelestir(il) && sade is not ("turkiye" or "turkey" or "merkez"));
        var parcalar = new[] { mahalle, sokak is null ? null : no is null ? sokak : $"{sokak} No: {no}" }.OfType<string>().Concat(bolge).Distinct().ToList();
        return parcalar.Count == 0 ? null : string.Join(", ", parcalar);
    }

    /// <summary>"+90 242 512 31 44" → "0242 512 31 44". On haneli numara çıkmazsa null döner.</summary>
    internal static string? Telefon(string? ham)
    {
        var rakamlar = string.Concat((ham ?? "").Split(';', ',')[0].Where(char.IsAsciiDigit)).TrimStart('0');
        if (rakamlar.Length == 12 && rakamlar.StartsWith("90")) rakamlar = rakamlar[2..];
        return rakamlar.Length == 10 ? $"0{rakamlar[..3]} {rakamlar[3..6]} {rakamlar[6..8]} {rakamlar[8..]}" : null;
    }

    /// <summary>"Mo-Sa 09:00-18:00" → "Pzt-Cmt 09:00-18:00". Tanınmayan yazım gösterilmez, yanlış saat vermektense boş kalır.</summary>
    internal static string? Saatler(string? ham)
    {
        if (ham is null) return null;
        if (ham is "24/7" or "00:00-24:00" or "Mo-Su 00:00-24:00") return "Her gün 24 saat açık";
        if (!SaatKalibi().IsMatch(ham)) return null;
        var metin = ham.Replace("Mo-Su", "Her gün").Replace("Su-Sa", "Her gün");
        if (!char.IsLetter(metin[0])) metin = "Her gün " + metin;
        foreach (var (kisa, turkce) in Gunler) metin = metin.Replace(kisa, turkce);
        return metin.Replace(" - ", "-").Replace("off", "kapalı");
    }

    internal static string? Site(string? ham)
    {
        if (ham is null) return null;
        if (!ham.Contains("://")) ham = "http://" + ham;
        return Uri.TryCreate(ham, UriKind.Absolute, out var adres) && adres.Scheme is "http" or "https" && adres.Host.Contains('.') ? adres.AbsoluteUri : null;
    }

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly (string, string)[] Gunler =
        [("Mo", "Pzt"), ("Tu", "Sal"), ("We", "Çar"), ("Th", "Per"), ("Fr", "Cum"), ("Sa", "Cmt"), ("Su", "Paz")];

    [GeneratedRegex(@"^((Mo|Tu|We|Th|Fr|Sa|Su)([-,](Mo|Tu|We|Th|Fr|Sa|Su))* )?(\d\d:\d\d ?- ?\d\d:\d\d(, ?\d\d:\d\d-\d\d:\d\d)*|off)(; ?(Mo|Tu|We|Th|Fr|Sa|Su)([-,](Mo|Tu|We|Th|Fr|Sa|Su))* (\d\d:\d\d-\d\d:\d\d(, ?\d\d:\d\d-\d\d:\d\d)*|off))*$")]
    private static partial Regex SaatKalibi();

    private static HttpClient IstemciYap()
    {
        var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        istemci.DefaultRequestHeaders.UserAgent.ParseAdd(Uygulama.InternetAdi);
        return istemci;
    }
}
