using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Arama sonuçlarındaki araç kartları.</summary>
public class AracKartlari : KartListesi<Arac>
{
    /// <summary>Kartta görünen yazılar; şablonda ${Ad} biçiminde kullanılır.</summary>
    private static readonly Dictionary<string, Func<Arac, string>> KartYazilari = new()
    {
        ["MarkaYazi"] = a => a.Marka.ToUpperInvariant(),
        ["ModelYazi"] = a => a.Model,
        ["Bilgi"] = a => $"{a.Kasa} · {a.YakitMetni}",
        ["Guc"] = a => $"{a.Beygir:N0} hp",
        ["Hizlanma"] = a => $"{a.SifirYuz:N1} sn",
        ["MenzilYazi"] = a => a.Menzil > 0 ? $"{a.Menzil:N0} km" : "–",
        ["Uretim"] = a => a.UretimYeri == "" ? "Üretim: –" : $"Üretim: {a.UretimYeri}",
        ["FiyatYazi"] = a => Uygulama.ModelIlanlari.TryGetValue(a.Id, out var ilanlar) ? $"₺ {ilanlar.EnDusuk:N0} / gün" : $"₺ {a.Fiyat:N0}",
        ["FiyatTuru"] = a => Uygulama.ModelIlanlari.ContainsKey(a.Id) ? "en düşük kira" : "araç değeri, örnek",
        ["IlanYazi"] = a => Uygulama.ModelIlanlari.TryGetValue(a.Id, out var ilanlar) ? $"{ilanlar.Sayi} ilan →" : "",
        ["Kunye"] = a => a.FotografKunyesi == "" ? "Fotoğraf yok" : $"Foto: {a.FotografKunyesi}",
        ["Dugme"] = a => Uygulama.Karsilastirma.Contains(a.Id) ? "✓ Eklendi" : "Karşılaştır"
    };

    protected override string Sablon => """
        <div class='kart'>
          <div class='foto'><img class='resim' src='${Foto}'/><div class='kunye'>${Kunye}</div></div>
          <div class='govde'>
            <div class='marka'>${MarkaYazi}</div>
            <div class='model'>${ModelYazi}</div>
            <div class='soluk'>${Bilgi}</div>
            <div class='degerler'>
              <div class='deger'><div class='etiket'>Güç</div><div class='sayi'>${Guc}</div></div>
              <div class='deger orta'><div class='etiket'>0-100</div><div class='sayi'>${Hizlanma}</div></div>
              <div class='deger'><div class='etiket'>Menzil</div><div class='sayi'>${MenzilYazi}</div></div>
            </div>
            <div class='soluk'>${Uretim}</div>
            <div class='fiyatlar'><div class='fiyat'>${FiyatYazi}</div><div class='ornek'>${FiyatTuru}</div><div class='bosluk'></div><div id='ilan' class='ilan'>${IlanYazi}</div></div>
            <div class='dugmeler'><div id='marka' class='dugme'>Marka</div><div id='karsilastir' class='dugme altin'>${Dugme}</div></div>
          </div>
        </div>
        """;

    protected override string EkStil => $$"""
        .degerler { display: flex; flex-direction: row; margin: 10px 0px 10px 0px; }
        .deger { flex-grow: 1; flex-basis: 0px; padding: 7px 9px; border-radius: 8px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .orta { margin: 0px 6px 0px 6px; }
        .etiket { font-size: 11px; color: {{Renkler.Kod("Metin3")}}; }
        .sayi { font-size: 14px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .fiyatlar { display: flex; flex-direction: row; align-items: center; margin: 8px 0px 10px 0px; }
        .ornek { font-size: 11px; color: {{Renkler.Kod("Soluk")}}; margin-left: 6px; }
        .bosluk { flex-grow: 1; }
        .ilan { font-size: 13px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; cursor: pointer; }
        """;

    public event Action<string>? MarkaIstendi;
    public event Action<int>? KarsilastirIstendi;
    public event Action<Arac>? IlanlarIstendi;

    public void IlanSayilariniYaz() => YazilariYenile();

    public AracKartlari() => Uygulama.KarsilastirmaDegisti += YazilariYenile;

    protected override void Dispose(bool disposing)
    {
        if (disposing) Uygulama.KarsilastirmaDegisti -= YazilariYenile;
        base.Dispose(disposing);
    }

    protected override IReadOnlyDictionary<string, Func<Arac, string>> Yazilar => KartYazilari;
    protected override int GovdeYuksekligi => 262;
    protected override Image? Foto(Arac a, int genislik, int yukseklik, Action hazir) => Resimler.Kucuk(a, genislik, yukseklik, hazir);

    protected override void Tiklandi(Arac a, string oge)
    {
        if (oge == "marka") MarkaIstendi?.Invoke(a.Marka);
        else if (oge == "karsilastir") KarsilastirIstendi?.Invoke(a.Id);
        else if (oge == "ilan" && Uygulama.ModelIlanlari.ContainsKey(a.Id)) IlanlarIstendi?.Invoke(a);
    }
}
