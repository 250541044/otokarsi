namespace OtoKarsi.Ekranlar;

/// <summary>İlanlar sayfasındaki kartlar.</summary>
public class IlanKartlari : KartListesi<Ilan>
{
    private static readonly Dictionary<string, Func<Ilan, string>> KartYazilari = new()
    {
        ["MarkaYazi"] = i => Uygulama.Araclar.Bul(i.AracId)?.Marka.ToUpperInvariant() ?? "",
        ["ModelYazi"] = i => Uygulama.Araclar.Bul(i.AracId)?.Model ?? "",
        ["DonanimYazi"] = i => i.Donanim == "" ? i.Renk : $"{i.Donanim} · {i.Renk}",
        ["Bilgi"] = i => $"{i.Yil} · {i.Kilometre:N0} km · {i.Yakit} · {i.Vites}",
        ["AyrintiYazi"] = i => i.KisaAyrinti == "" ? "Ayrıntı belirtilmedi" : i.KisaAyrinti,
        ["KurumYazi"] = i => $"{i.Kurum?.Unvan} · {i.Sehir}",
        ["FiyatYazi"] = i => i.FiyatMetni,
        ["TurYazi"] = i => i.Yayinda ? i.TurAdi : "Yayında değil",
        ["Kunye"] = i => i.FotografNo > 0 ? "İlan fotoğrafı" : "Temsili fotoğraf"
    };

    public event Action<Ilan>? IlanIstendi;

    protected override IReadOnlyDictionary<string, Func<Ilan, string>> Yazilar => KartYazilari;
    protected override int GovdeYuksekligi => 206;
    protected override Image? Foto(Ilan i, int genislik, int yukseklik) => Resimler.IlanFotografi(i, genislik, yukseklik);
    protected override void Tiklandi(Ilan i, string oge) => IlanIstendi?.Invoke(i);

    protected override string Sablon => """
        <div class='kart tikla'>
          <div class='foto'><img class='resim' src='${Foto}'/><div class='tur'>${TurYazi}</div><div class='kunye'>${Kunye}</div></div>
          <div class='govde'>
            <div class='marka'>${MarkaYazi}</div>
            <div class='model'>${ModelYazi}</div>
            <div class='soluk'>${DonanimYazi}</div>
            <div class='soluk'>${Bilgi}</div>
            <div class='soluk'>${AyrintiYazi}</div>
            <div class='fiyat ayri'>${FiyatYazi}</div>
            <div class='soluk'>${KurumYazi}</div>
          </div>
        </div>
        """;

    protected override string EkStil => """
        .tikla { cursor: pointer; }
        .tur { position: absolute; left: 10px; top: 10px; padding: 4px 11px; border-radius: 12px; background-color: #D4AF37; color: #0A0A0A; font-size: 12px; font-family: 'Segoe UI Semibold'; }
        .ayri { margin: 10px 0px 6px 0px; }
        """;
}
