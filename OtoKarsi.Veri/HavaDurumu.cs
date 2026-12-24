using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;

namespace OtoKarsi.Veri;

public enum HavaTuru { Acik, Bulutlu, Sisli, Yagmurlu, Karli }

public record GunlukHava(DateOnly Gun, int Kod, double EnDusuk, double EnYuksek)
{
    public HavaTuru Tur => Hava.TurBul(Kod);
}

/// <summary>Bir şehrin şu anki havası ve yedi günlük tahmini.</summary>
public record Hava(double Sicaklik, double Hissedilen, int Kod, DateTime Saat, IReadOnlyList<GunlukHava> Gunler)
{
    public HavaTuru Tur => TurBul(Kod);

    // Dünya Meteoroloji Örgütü'nün (WMO) hava kodları
    public string Durum => Kod switch
    {
        0 => "açık", 1 => "az bulutlu", 2 => "parçalı bulutlu", 3 => "kapalı", 45 or 48 => "sisli",
        >= 51 and <= 57 => "çisenti", >= 61 and <= 67 => "yağmurlu", >= 71 and <= 77 => "karlı",
        >= 80 and <= 82 => "sağanak yağışlı", 85 or 86 => "kar sağanaklı", >= 95 => "gök gürültülü", _ => "bulutlu"
    };

    /// <summary>Yedi günlük tahmine göre sürücüye tek cümlelik bilgi.</summary>
    public string YolBilgisi
    {
        get
        {
            var kar = Gunler.Count(g => g.Tur == HavaTuru.Karli);
            var yagmur = Gunler.Count(g => g.Tur == HavaTuru.Yagmurlu);
            var don = Gunler.Count(g => g.EnDusuk < 0);
            if (kar > 0) return $"Önümüzdeki yedi günün {kar} gününde kar bekleniyor, kış lastiği şart.";
            if (don > 0) return $"Önümüzdeki yedi günün {don} gününde sıcaklık sıfırın altına iniyor, sabah buzlanmaya dikkat.";
            if (Gunler.Any(g => g.EnYuksek >= 35)) return "Bu hafta çok sıcak, aracı gölgeye park et.";
            return yagmur > 0 ? $"Önümüzdeki yedi günün {yagmur} gününde yağmur bekleniyor, yol ıslak olabilir." : "Önümüzdeki yedi günde kar, don ya da yağmur beklenmiyor.";
        }
    }

    internal static HavaTuru TurBul(int kod) => kod switch
    {
        0 or 1 => HavaTuru.Acik, 45 or 48 => HavaTuru.Sisli, >= 71 and <= 77 or 85 or 86 => HavaTuru.Karli,
        >= 51 => HavaTuru.Yagmurlu, _ => HavaTuru.Bulutlu
    };
}

public interface IHavaDurumu
{
    /// <summary>İnternet ya da servis yoksa null döner.</summary>
    Task<Hava?> Getir(SehirIklimi sehir);
}

/// <summary>Open-Meteo'nun ücretsiz ve anahtarsız servisi. Yalnızca seçilen ilin koordinatı gönderilir.</summary>
public class OpenMeteo : IHavaDurumu
{
    private static readonly TimeSpan Gecerlilik = TimeSpan.FromMinutes(15);
    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly ConcurrentDictionary<string, (DateTime Alindi, Hava Hava)> _bellek = [];

    public async Task<Hava?> Getir(SehirIklimi sehir)
    {
        if (_bellek.TryGetValue(sehir.Ad, out var kayit) && DateTime.UtcNow - kayit.Alindi < Gecerlilik) return kayit.Hava;
        try
        {
            var adres = string.Create(CultureInfo.InvariantCulture, $"https://api.open-meteo.com/v1/forecast?latitude={sehir.Enlem}&longitude={sehir.Boylam}")
                + "&current=temperature_2m,apparent_temperature,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min&forecast_days=7&timezone=Europe%2FIstanbul";
            using var cevap = JsonDocument.Parse(await Istemci.GetStringAsync(adres));
            var hava = Oku(cevap.RootElement);
            _bellek[sehir.Ad] = (DateTime.UtcNow, hava);
            return hava;
        }
        catch (Exception hata) when (hata is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private static Hava Oku(JsonElement kok)
    {
        var simdi = kok.GetProperty("current");
        var gunluk = kok.GetProperty("daily");
        var kodlar = gunluk.GetProperty("weather_code");
        var dusukler = gunluk.GetProperty("temperature_2m_min");
        var yuksekler = gunluk.GetProperty("temperature_2m_max");
        var gunler = gunluk.GetProperty("time").EnumerateArray()
            .Select((gun, i) => new GunlukHava(DateOnly.ParseExact(gun.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                kodlar[i].GetInt32(), dusukler[i].GetDouble(), yuksekler[i].GetDouble())).ToList();
        return new Hava(simdi.GetProperty("temperature_2m").GetDouble(), simdi.GetProperty("apparent_temperature").GetDouble(),
            simdi.GetProperty("weather_code").GetInt32(), DateTime.Parse(simdi.GetProperty("time").GetString()!, CultureInfo.InvariantCulture), gunler);
    }
}
