using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;

namespace OtoKarsi.Veri;

/// <summary>
/// Programın dili. Ekranlar Türkçe yazılır; İngilizce seçiliyken gösterilecek yazı buradan geçer ve ingilizce.tsv sözlüğünden çevrilir.
/// Sözlükte bulunmayan yazı (kişi ve kurum adları, ilan açıklamaları) olduğu gibi kalır.
/// </summary>
public static partial class Dil
{
    private const int EnCokOnbellek = 5000;

    private sealed record Kalip(Regex Desen, string Parca, string Ingilizce, int Uzunluk);

    private static readonly Lazy<(Dictionary<string, string> Tam, List<Kalip> Kaliplar)> Sozluk = new(SozluguOku);
    private static readonly ConcurrentDictionary<string, string> Onbellek = new();

    public static bool Ingilizce { get; set; }

    /// <summary>Sözlükte olmayan Türkçe yazıları haber verir, eksikleri bulmak için testlerde kullanılır.</summary>
    public static Action<string>? Bulunamadi { get; set; }

    [GeneratedRegex(@"\{(#?)\}")]
    private static partial Regex Bosluk();
    [GeneratedRegex(@"(?<=[.?!]) +(?=[A-ZÇĞİÖŞÜ0-9])")]
    private static partial Regex CumleArasi();
    [GeneratedRegex(@"\b\d{1,2} (?:Ocak|Şubat|Mart|Nisan|Mayıs|Haziran|Temmuz|Ağustos|Eylül|Ekim|Kasım|Aralık)\b|^(?:Oca|Şub|Mar|Nis|May|Haz|Tem|Ağu|Eyl|Eki|Kas|Ara) \d{4}$")]
    private static partial Regex Tarih();
    [GeneratedRegex(@"(?<![\d.,])1 (day|year|seat|review|listing|car|place|model|litre)s\b")]
    private static partial Regex Tekil();
    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Sozcuk();
    [GeneratedRegex(@">([^<>$]*\p{L}[^<>$]*)<")]
    private static partial Regex SablonYazisi();

    private static readonly Dictionary<string, string> TarihSozcukleri = new()
    {
        ["Ocak"] = "January", ["Şubat"] = "February", ["Mart"] = "March", ["Nisan"] = "April", ["Mayıs"] = "May", ["Haziran"] = "June",
        ["Temmuz"] = "July", ["Ağustos"] = "August", ["Eylül"] = "September", ["Ekim"] = "October", ["Kasım"] = "November", ["Aralık"] = "December",
        ["Oca"] = "Jan", ["Şub"] = "Feb", ["Mar"] = "Mar", ["Nis"] = "Apr", ["May"] = "May", ["Haz"] = "Jun",
        ["Tem"] = "Jul", ["Ağu"] = "Aug", ["Eyl"] = "Sep", ["Eki"] = "Oct", ["Kas"] = "Nov", ["Ara"] = "Dec",
        ["Pazartesi"] = "Monday", ["Salı"] = "Tuesday", ["Çarşamba"] = "Wednesday", ["Perşembe"] = "Thursday", ["Cuma"] = "Friday", ["Cumartesi"] = "Saturday", ["Pazar"] = "Sunday"
    };

    /// <summary>Türkçe seçiliyse yazıyı değiştirmez.</summary>
    public static string Cevir(string yazi)
    {
        if (!Ingilizce || string.IsNullOrWhiteSpace(yazi)) return yazi;
        if (Onbellek.TryGetValue(yazi, out var hazir)) return hazir;
        var oz = yazi.Trim();
        var sonuc = Bul(oz);
        if (sonuc is null && oz.Any("çğıöşüÇĞİÖŞÜ".Contains)) Bulunamadi?.Invoke(oz);
        var bas = yazi.IndexOf(oz[0]);
        // Cümle sonundaki nokta önündeki yazıya bitişik durur, "1 days" yerine "1 day" yazılır
        sonuc = sonuc is null ? yazi : (sonuc == "." ? "" : yazi[..bas]) + Tekil().Replace(sonuc, "1 $1") + yazi[(bas + oz.Length)..];
        if (Onbellek.Count > EnCokOnbellek) Onbellek.Clear();
        return Onbellek[yazi] = sonuc;
    }

    /// <summary>HTML kart şablonundaki sabit yazıları çevirir, etiketlere ve ${Alan} yerlerine dokunmaz.</summary>
    public static string SablonCevir(string sablon) =>
        Ingilizce ? SablonYazisi().Replace(sablon, m => $">{Cevir(m.Groups[1].Value)}<") : sablon;

    private static string? Bul(string yazi)
    {
        var (tam, kaliplar) = Sozluk.Value;
        if (tam.TryGetValue(yazi, out var hazir)) return hazir;
        foreach (var kalip in kaliplar)
        {
            if (yazi.Length < kalip.Uzunluk || !yazi.Contains(kalip.Parca, StringComparison.Ordinal)) continue;
            var uyan = kalip.Desen.Match(yazi);
            // Boşluğa birden çok cümle düştüyse kalıp yazının tamamına değil bir cümlesine aittir
            if (!uyan.Success || uyan.Groups.Values.Skip(1).Any(g => CumleArasi().IsMatch(g.Value))) continue;
            var sira = 0;
            return Bosluk().Replace(YerliBosluk().Replace(kalip.Ingilizce, m => Cevir(uyan.Groups[int.Parse(m.Groups[1].Value)].Value)), _ => Cevir(uyan.Groups[++sira].Value));
        }
        if (Tarih().IsMatch(yazi)) return Sozcuk().Replace(yazi, m => TarihSozcukleri.GetValueOrDefault(m.Value, m.Value));
        foreach (var ayrac in new[] { "\n", "<br>", " · ", " → " })
            if (yazi.Contains(ayrac)) return Birlestir(yazi.Split(ayrac), ayrac);
        if (CumleArasi().IsMatch(yazi)) return Birlestir(CumleArasi().Split(yazi), " ");
        if (yazi.EndsWith('.') && Bul(yazi[..^1]) is { } noktasiz) return noktasiz + ".";
        var parcalar = yazi.Split(", ");
        return parcalar.Length > 1 && parcalar.All(p => p.Length < 40) ? Birlestir(parcalar, ", ") : null;
    }

    [GeneratedRegex(@"\{([1-9])\}")]
    private static partial Regex YerliBosluk();

    private static string? Birlestir(string[] parcalar, string ayrac)
    {
        var yeni = parcalar.Select(Cevir).ToArray();
        return yeni.SequenceEqual(parcalar) ? null : string.Join(ayrac, yeni);
    }

    /// <summary>Satır: Türkçesi, sekme, İngilizcesi. {} her yazıya, {#} yalnızca sayıya uyar. ⏎ satır sonudur.</summary>
    private static (Dictionary<string, string>, List<Kalip>) SozluguOku()
    {
        var tam = new Dictionary<string, string>();
        var kaliplar = new List<Kalip>();
        foreach (var satir in File.ReadLines(Path.Combine(AracDeposu.KaynakKlasoru, "ingilizce.tsv"), Encoding.UTF8))
        {
            if (satir.Length == 0 || satir[0] == '#' || satir.Replace("⏎", "\n").Split('\t') is not [var turkce, var ingilizce]) continue;
            if (!Bosluk().IsMatch(turkce))
            {
                tam[turkce] = ingilizce;
                continue;
            }
            var desen = new StringBuilder("^");
            var son = 0;
            foreach (Match m in Bosluk().Matches(turkce))
            {
                desen.Append(Regex.Escape(turkce[son..m.Index])).Append(m.Groups[1].Value == "#" ? @"([\d.,:]+)" : "(.+?)");
                son = m.Index + m.Length;
            }
            desen.Append(Regex.Escape(turkce[son..])).Append('$');
            var parcalar = Bosluk().Replace(turkce, "\0").Split('\0');
            kaliplar.Add(new Kalip(new Regex(desen.ToString(), RegexOptions.CultureInvariant), parcalar.MaxBy(p => p.Length)!, ingilizce, parcalar.Sum(p => p.Length)));
        }
        return (tam, kaliplar.OrderByDescending(k => k.Uzunluk).ToList()); // en belirgin kalıp önce denenir
    }
}
