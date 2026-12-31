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
    [GeneratedRegex(@"\b(?:hasar|boya(?!t)|kaza(?!n)|degisen|tramer|garanti|bakimli|temiz|tek sahip|ilk sahip|sunroof|cam tavan|klima|[2-9] (?:kisilik|koltuk)|(?:iki|uc|dort|bes|alti|yedi|sekiz|dokuz) (?:kisilik|koltuk)|\d+(?:[.,]\d+)? ?(?:litre|lt|l)\b|koltuk|airbag|hava yastig|isofix|4x4|dort ceker|kamera|navigasyon|bagaj|sensor|donanim|guvenlik|indirim)")]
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
        var kayit = AracDeposu.Sadelestir($"{ilan?.Aciklama} {ilan?.Donanim} {ilan?.DonanimListesi} {ilan?.Hasar} {ilan?.Cekis} {(ilan?.Cekis == "4x4" ? "dört çeker" : "")}"
            + (ilan?.Koltuk is { } koltuk ? $" {koltuk} kişilik {koltuk} koltuk" : "") + (ilan?.Bagaj is { } bagaj ? $" bagaj {bagaj} litre {bagaj} lt {bagaj} l" : "")
            + (ilan?.Tuketim is { } t ? string.Concat(new[] { "0.#", "0.0" }.Select(b => t.ToString(b, Turkce)).Select(m => $" {m} litre {m} lt {m} l")) : ""));
        if (KayittaOlmali().Matches(yalin).Any(m => !kayit.Contains(m.Value))) return false;
        if (yalin.Contains("sifir") && ilan?.Kilometre != 0) return false;
        if ((istek.Butce is null || ilan is null) && yalin.Contains("butce")) return false;
        if (ilan is null && (yalin.Contains("fiyat") || yalin.Contains("ucuz"))) return false; // katalogda günlük kira yazmaz
        if (Iddia().IsMatch(yalin) || (aday.Uymayan.Count > 0 && IstekSozu().IsMatch(yalin))) return false;

        var bilinen = Sayi().Matches($"{istek.Ihtiyac} {ilan?.Aciklama} {ilan?.Donanim} {arac.TamAd}").Select(m => Rakamlar(m.Value))
            .Concat(new[] { ilan?.Fiyat ?? 0, istek.Butce ?? 0, ilan?.Yil ?? 0, ilan?.Kilometre ?? 0, aday.Beygir, arac.Menzil, 0, 100,
                ilan?.Koltuk ?? 0, ilan?.Bagaj ?? 0, ilan?.GunlukKm ?? 0, ilan?.Depozito ?? 0, ilan?.EnAzYas ?? 0, ilan?.EnAzEhliyetYili ?? 0, ilan?.Cekis == "4x4" ? 4 : 0 }.Select(s => s.ToString("0", CultureInfo.InvariantCulture)))
            .Concat(new[] { arac.SifirYuz, ilan?.Tuketim ?? 0 }.SelectMany(s => new[] { s.ToString("0.0", CultureInfo.InvariantCulture), s.ToString("0.#", CultureInfo.InvariantCulture) }).Select(Rakamlar)).ToHashSet();
        return Sayi().Matches(neden).All(m => bilinen.Contains(Rakamlar(m.Value)));
    }

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static string Rakamlar(string sayi) => string.Concat(sayi.Where(char.IsAsciiDigit));

    /// <summary>Yalnızca kayıttaki bilgilerle yazılan neden.</summary>
    public static string Yaz(Aday aday, OneriIstegi istek)
    {
        var (arac, ilan) = (aday.Arac, aday.Ilan);
        var butce = istek.Butce is null || ilan is null ? "" : " Fiyatı bütçene uyuyor.";
        var hiz = $"{aday.Beygir} hp gücünde, 0-100 hızlanması {arac.SifirYuz.ToString("0.#", Turkce)} saniye."
            + (ilan is { KisaAyrinti: not "" } ? $" {ilan.KisaAyrinti.Replace(" · ", ", ")}." : "")
            + (ilan is { Kirada: true } ? $" {ilan.DurumAdi}." : "");
        return (aday.Uymayan.Count == 0 && ilan is not null && ilan.Sehir == istek.Sehir ? $"Yaşadığın şehirde, {ilan.Sehir} ilanı. " : "") + hiz + butce;
    }
}
