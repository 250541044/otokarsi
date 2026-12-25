using System.Globalization;
using System.Text.RegularExpressions;

namespace OtoKarsi.Veri;

/// <summary>
/// Yapay zekânın yazdığı nedeni aracın kaydıyla karşılaştırır. Kayda uymayan ya da kayıtta olmayan bir bilgi varsa
/// o yazı kullanılmaz, yerine programın kayıttan yazdığı neden gösterilir.
/// </summary>
public partial class NedenDenetimi(OzellikOkuyucu okuyucu)
{
    private const int EnKisa = 15, EnUzun = 260, TurkceArananUzunluk = 40;

    // Yalnızca ilanda yazıyorsa söylenebilecek bilgiler
    [GeneratedRegex(@"\b(?:hasar|boya(?!t)|kaza(?!n)|degisen|tramer|garanti|bakimli|temiz|tek sahip|ilk sahip|sunroof|cam tavan|klima|koltuk|[5-9] kisilik|airbag|hava yastig|isofix|4x4|dort ceker|kamera|navigasyon|bagaj|sensor|donanim|guvenlik|indirim)")]
    private static partial Regex KayittaOlmali();
    [GeneratedRegex(@"\d+(?:[.,]\d+)*")]
    private static partial Regex Sayi();
    [GeneratedRegex(@"butce\w*\s+(?:(?:cok|biraz|az|hafif)\s+)?(?:as(?!mi|ma)\w*|ustu\w*|uzeri\w*)|butce\w*\s+(?:cok|biraz|az|hafif)\s+as\w*|\ben (?:ucuz|guclu|hizli|yeni|ekonomik|dusuk|yuksek|uygun fiyat)|\btek secenek")]
    private static partial Regex Iddia();
    [GeneratedRegex(@"\b(?:renk|reng|istedig|aradig|sart)")]
    private static partial Regex IstekSozu();

    public bool Uygun(string neden, Aday aday, OneriIstegi istek)
    {
        var (arac, ilan) = (aday.Arac, aday.Ilan);
        if (neden.Length is < EnKisa or > EnUzun) return false;
        if (neden.Length >= TurkceArananUzunluk && !neden.Any("çğıöşüÇĞİÖŞÜ".Contains)) return false; // Türkçe harfsiz yazmış
        if (okuyucu.Oku(neden).Any(b => !OneriSartlari.Tasiyor(b.Ozellik, arac, ilan))) return false;

        var yalin = AracDeposu.Sadelestir(neden);
        var kayit = AracDeposu.Sadelestir($"{ilan?.Aciklama} {ilan?.Donanim}");
        if (KayittaOlmali().Matches(yalin).Any(m => !kayit.Contains(m.Value))) return false;
        if (yalin.Contains("sifir") && ilan?.Kilometre != 0) return false;
        if (istek.Butce is null && yalin.Contains("butce")) return false;
        if (Iddia().IsMatch(yalin) || (aday.Uymayan.Count > 0 && IstekSozu().IsMatch(yalin))) return false;

        var bilinen = Sayi().Matches($"{istek.Ihtiyac} {ilan?.Aciklama} {ilan?.Donanim} {arac.TamAd}").Select(m => Rakamlar(m.Value))
            .Concat(new[] { ilan?.Fiyat ?? arac.Fiyat, istek.Butce ?? 0, ilan?.Yil ?? 0, ilan?.Kilometre ?? 0, arac.Beygir, arac.Menzil, 0, 100 }.Select(s => s.ToString("0", CultureInfo.InvariantCulture)))
            .Append(Rakamlar(arac.SifirYuz.ToString("0.0", CultureInfo.InvariantCulture))).ToHashSet();
        return Sayi().Matches(neden).All(m => bilinen.Contains(Rakamlar(m.Value)));
    }

    private static string Rakamlar(string sayi) => string.Concat(sayi.Where(char.IsAsciiDigit));

    /// <summary>Yalnızca kayıttaki bilgilerle yazılan neden.</summary>
    public static string Yaz(Aday aday, OneriIstegi istek)
    {
        var (arac, ilan) = (aday.Arac, aday.Ilan);
        var butce = istek.Butce is null ? "" : ilan is null ? " Örnek fiyatı bütçene uyuyor." : " Fiyatı bütçene uyuyor.";
        var hiz = $"{arac.Beygir} hp gücünde, 0-100 hızlanması {arac.SifirYuz.ToString("0.#", CultureInfo.GetCultureInfo("tr-TR"))} saniye.";
        return (aday.Uymayan.Count == 0 && ilan is not null && ilan.Sehir == istek.Sehir ? $"Yaşadığın şehirde, {ilan.Sehir} ilanı. " : "") + hiz + butce;
    }
}
