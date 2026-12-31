namespace OtoKarsi.Veri;

/// <summary>Adayların şartlara ne kadar uyduğu.</summary>
public enum Uyum { Tam, BilgiEksik, EnYakin }

public record AdayListesi(IReadOnlyList<Aday> Adaylar, Uyum Uyum);

/// <summary>Önerilebilecek araçları hazırlar. Bütçe ve yazılan şartları yapay zekâ değil program uygular.</summary>
public static class AdaySecici
{
    private const int EnCokAday = 200;

    public static AdayListesi Sec(OneriIstegi istek, OneriSartlari sartlar, IEnumerable<Ilan> ilanlar, AracDeposu araclar)
    {
        (Aday Aday, int Bilinmeyen) Hazirla(string kod, Arac arac, Ilan? ilan)
        {
            var (uymayan, bilinmeyen) = sartlar.Denetle(arac, ilan);
            return (new Aday(kod, arac, ilan) { Uymayan = uymayan, Bilinmeyen = bilinmeyen }, bilinmeyen.Count);
        }

        var yayindakiler = ilanlar.ToList();
        var hepsi = new IlanFiltre { FiyatMax = istek.Butce }.Uygula(yayindakiler, araclar)
            .OrderByDescending(i => i.Sehir == istek.Sehir).ThenBy(i => i.Kirada).Select(i => Hazirla($"I{i.Id}", araclar.Bul(i.AracId)!, i)).ToList();
        // Hiç ilan yokken model tipi önerilir. Katalogda günlük kira yazmadığı için ilan varken modeller karıştırılmaz.
        if (yayindakiler.Count == 0) hepsi.AddRange(araclar.Hepsi.OrderBy(a => a.Fiyat).Select(a => Hazirla($"K{a.Id}", a, null)));

        AdayListesi Liste(IEnumerable<(Aday Aday, int Bilinmeyen)> secilen, Uyum uyum) => new(secilen.Select(a => a.Aday).Take(EnCokAday).ToList(), uyum);
        var uyan = hepsi.Where(a => a.Aday.Uymayan.Count == 0).ToList();
        if (uyan.Any(a => a.Bilinmeyen == 0)) return Liste(uyan.Where(a => a.Bilinmeyen == 0), Uyum.Tam);
        if (uyan.Count > 0) return Liste(uyan.Where(a => a.Bilinmeyen == uyan.Min(u => u.Bilinmeyen)), Uyum.BilgiEksik);
        var enAz = hepsi.Select(a => a.Aday.Uymayan.Count).DefaultIfEmpty().Min();
        return Liste(hepsi.Where(a => a.Aday.Uymayan.Count == enAz), Uyum.EnYakin);
    }
}

/// <summary>
/// Öneriyi baştan sona yürütür: şartları okur, uyan araçları seçer, yapay zekâya sorar, yazdığını kayıtla denetler.
/// Ekranda görünen fiyat, renk ve şart bilgileri hep kayıttan gelir.
/// </summary>
public static class AracDanismani
{
    private const int EnCokOneri = 3;

    /// <summary>Bütçeye uyan araç yoksa null döner.</summary>
    public static async Task<OneriSonucu?> Oner(OneriIstegi istek, IEnumerable<Ilan> ilanlar, AracDeposu araclar, IAracOnerici onerici)
    {
        var okuyucu = new OzellikOkuyucu(araclar.Hepsi);
        var sartlar = await SartlariOku(istek.Ihtiyac, okuyucu, onerici).ConfigureAwait(false);
        istek = istek with { Butce = istek.Butce ?? sartlar.Butce, Sehir = istek.Sehir ?? sartlar.Sehir };
        var (adaylar, uyum) = AdaySecici.Sec(istek, sartlar, ilanlar, araclar);
        if (adaylar.Count == 0) return null;

        IReadOnlyList<Onerilen> secilen = [];
        var cevapYok = false;
        try { secilen = await onerici.Oner(istek, adaylar).ConfigureAwait(false); }
        catch (YapayZekaHatasi hata) when (hata.Gecici) { cevapYok = true; }

        var denetim = new NedenDenetimi(okuyucu);
        var yapayZeka = secilen.Count > 0;
        if (!yapayZeka) // cevap gelmedi ya da hiçbirini seçmedi: listenin başındakiler
            secilen = adaylar.Take(EnCokOneri).Select(a => new Onerilen(a, "")).ToList();
        // Denetim Türkçe yazıyı okuyabildiği için İngilizcede nedeni her zaman program yazar
        secilen = secilen.Select(o => !Dil.Ingilizce && denetim.Uygun(o.Neden, o.Aday, istek) ? o : o with { Neden = NedenDenetimi.Yaz(o.Aday, istek) }).ToList();
        return new OneriSonucu(OzetYaz(istek, sartlar, uyum, adaylar, secilen, cevapYok), secilen, yapayZeka);
    }

    /// <summary>Yazıyı yapay zekâ okur. Cevap vermezse programın sözcük listesi kullanılır.</summary>
    private static async Task<OneriSartlari> SartlariOku(string ihtiyac, OzellikOkuyucu okuyucu, IAracOnerici onerici)
    {
        if (ihtiyac == "") return new OneriSartlari("", okuyucu);
        try { return new OneriSartlari(await onerici.IstegiOku(ihtiyac, okuyucu).ConfigureAwait(false), okuyucu); }
        catch (YapayZekaHatasi hata) when (hata.Gecici) { return new OneriSartlari(ihtiyac, okuyucu); }
    }

    private static string OzetYaz(OneriIstegi istek, OneriSartlari sartlar, Uyum uyum, IReadOnlyList<Aday> adaylar, IReadOnlyList<Onerilen> secilen, bool cevapYok)
    {
        var katalogdan = adaylar.All(a => a.Ilan is null);
        var butce = istek.Butce is { } b && !katalogdan ? $"günlüğü en çok ₺ {b:N0}" : "";
        var hepsi = string.Join(", ", new[] { sartlar.ToString(), butce }.Where(s => s != ""));
        var ozet = uyum switch
        {
            _ when katalogdan => $"Şu an yayında kiralık ilan yok, katalogdan modeller seçtim{(hepsi == "" ? "." : $": {hepsi}.")} Günlük fiyat, renk ve kilometre gibi bilgiler ancak ilanda belli olur.",
            Uyum.EnYakin => $"Şartlarının hepsine uyan kiralık araç yok ({hepsi}). En yakın olanları gösteriyorum, uymayan yanları kartlarda yazıyor.",
            Uyum.BilgiEksik => $"Şartlarının hepsini ilanında yazan kiralık araç yok ({hepsi}). Uyabilecek olanları gösteriyorum; ilanda yazmayan bilgiyi kuruma sor.",
            _ when hepsi == "" => "Anlattığına göre kiralık araçlardan seçtim.",
            _ => $"Şunlara uyan kiralık araçlardan seçtim: {hepsi}."
        };
        if (istek.Sehir is { } sehir && secilen.Any(o => o.Aday.Ilan is not null) && !adaylar.Any(a => a.Ilan?.Sehir == sehir))
            ozet += $" {sehir} için uygun ilan yok, başka şehirlerdekilere baktım.";
        var bakilamayan = sartlar.Bakilamayan.ToList();
        if (sartlar.BagajOnemli && secilen.All(o => o.Aday.Ilan?.Bagaj is null)) bakilamayan.Add("bagaj hacmi");
        if (sartlar.TuketimOnemli && secilen.All(o => o.Aday.Ilan?.Tuketim is null)) bakilamayan.Add("yakıt tüketimi");
        if (bakilamayan.Count > 0) ozet += $" Kayıtlarda bulunmadığı için bakamadıklarım: {string.Join(", ", bakilamayan)}.";
        if (sartlar.SatinAlacak) ozet += " Burada araç satılmaz, yalnızca kiralanır.";
        if (cevapYok) ozet += " Yapay zekâ şu an cevap vermedi, bu yüzden seçimi program yaptı.";
        return ozet;
    }
}
