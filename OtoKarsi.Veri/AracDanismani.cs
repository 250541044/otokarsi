namespace OtoKarsi.Veri;

/// <summary>Adayların şartlara ne kadar uyduğu.</summary>
public enum Uyum { Tam, BilgiEksik, EnYakin }

public record AdayListesi(IReadOnlyList<Aday> Adaylar, Uyum Uyum);

/// <summary>Önerilebilecek araçları hazırlar. Tür, bütçe ve yazılan şartları yapay zekâ değil program uygular.</summary>
public static class AdaySecici
{
    private const int YeterliIlan = 5, EnCokAday = 200;

    public static AdayListesi Sec(OneriIstegi istek, OneriSartlari sartlar, IEnumerable<Ilan> ilanlar, AracDeposu araclar)
    {
        (Aday Aday, int Bilinmeyen) Hazirla(string kod, Arac arac, Ilan? ilan)
        {
            var (uymayan, bilinmeyen) = sartlar.Denetle(arac, ilan);
            return (new Aday(kod, arac, ilan) { Uymayan = uymayan, Bilinmeyen = bilinmeyen }, bilinmeyen.Count);
        }

        var hepsi = new IlanFiltre { Tur = istek.Tur, FiyatMax = istek.Butce }.Uygula(ilanlar, araclar)
            .OrderByDescending(i => i.Sehir == istek.Sehir).Select(i => Hazirla($"I{i.Id}", araclar.Bul(i.AracId)!, i)).ToList();
        // Uyan satılık ilan azsa katalogdaki modeller de eklenir. Katalogda günlük kira fiyatı olmadığı için kiralıkta eklenmez.
        var uyanIlanlar = hepsi.Where(a => a.Aday.Uymayan.Count == 0).Select(a => a.Aday.Arac.Id).ToHashSet();
        if (istek.Tur == IlanTuru.Satilik && uyanIlanlar.Count < YeterliIlan)
            hepsi.AddRange(araclar.Ara(new AracFiltre { FiyatMax = istek.Butce }).Where(a => !uyanIlanlar.Contains(a.Id)).Select(a => Hazirla($"K{a.Id}", a, null)));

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
        if (!yapayZeka) // cevap gelmedi ya da hiçbirini seçmedi: önce ilanlar, sonra bütçeye en yakın modeller
            secilen = adaylar.OrderBy(a => a.Ilan is null).ThenByDescending(a => a.Ilan is null ? a.Arac.Fiyat : 0).Take(EnCokOneri).Select(a => new Onerilen(a, "")).ToList();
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
        var tur = istek.Tur == IlanTuru.Kiralik ? "kiralık" : "satılık";
        var butce = istek.Butce is { } b ? $"{(istek.Tur == IlanTuru.Kiralik ? "günlüğü " : "")}en çok ₺ {b:N0}" : "";
        var hepsi = string.Join(", ", new[] { sartlar.Yaz(istek.Tur), butce }.Where(s => s != ""));
        var katalogdan = istek.Tur == IlanTuru.Satilik && adaylar.All(a => a.Ilan is null);
        var ozet = uyum switch
        {
            Uyum.EnYakin => $"Şartlarının hepsine uyan {tur} araç yok ({hepsi}). En yakın olanları gösteriyorum, uymayan yanları kartlarda yazıyor.",
            Uyum.BilgiEksik when adaylar.All(a => a.Ilan is null) => $"Bu şartlara uyan satılık ilan yok ({hepsi}). Katalogdan modeller seçtim; renk, kilometre, koltuk gibi bilgiler ancak ilanda belli olur.",
            Uyum.BilgiEksik => $"Şartlarının hepsini ilanında yazan {tur} araç yok ({hepsi}). Uyabilecek olanları gösteriyorum; ilanda yazmayan bilgiyi kuruma sor.",
            _ when katalogdan => $"Uygun satılık ilan yok, katalogdan seçtim{(hepsi == "" ? "." : $": {hepsi}.")}",
            _ when hepsi == "" => $"Anlattığına göre {tur} araçlardan seçtim.",
            _ => $"Şunlara uyan {tur} araçlardan seçtim: {hepsi}."
        };
        if (istek.Sehir is { } sehir && secilen.Any(o => o.Aday.Ilan is not null) && !adaylar.Any(a => a.Ilan?.Sehir == sehir))
            ozet += $" {sehir} için uygun ilan yok, başka şehirlerdekilere baktım.";
        var bakilamayan = sartlar.Bakilamayan.ToList();
        if (sartlar.BagajOnemli && secilen.All(o => o.Aday.Ilan?.Bagaj is null)) bakilamayan.Add("bagaj hacmi");
        if (sartlar.TuketimOnemli && secilen.All(o => o.Aday.Ilan?.Tuketim is null)) bakilamayan.Add("yakıt tüketimi");
        if (bakilamayan.Count > 0) ozet += $" Kayıtlarda bulunmadığı için bakamadıklarım: {string.Join(", ", bakilamayan)}.";
        if (sartlar.Tur is { } yazilan && yazilan != istek.Tur) ozet += $" Yazında {(yazilan == IlanTuru.Kiralik ? "kiralık" : "satılık")} diyorsun ama üstte {tur} seçili.";
        if (cevapYok) ozet += " Yapay zekâ şu an cevap vermedi, bu yüzden seçimi program yaptı.";
        return ozet;
    }
}
