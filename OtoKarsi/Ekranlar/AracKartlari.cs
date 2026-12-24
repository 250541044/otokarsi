using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Tile;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Arama sonuçlarını sitedeki gibi fotoğraflı kartlarla gösterir (DevExpress TileView, HTML/CSS şablonu).</summary>
public class AracKartlari : GridControl
{
    private const int EnAzGenislik = 280, Aralik = 16, GovdeYuksekligi = 262;

    /// <summary>Kartta görünen yazılar; şablonda ${Ad} biçiminde kullanılır.</summary>
    private static readonly Dictionary<string, Func<Arac, string>> Yazilar = new()
    {
        ["MarkaYazi"] = a => a.Marka.ToUpperInvariant(),
        ["ModelYazi"] = a => a.Model,
        ["Bilgi"] = a => $"{a.Kasa} · {a.YakitMetni}",
        ["Guc"] = a => $"{a.Beygir:N0} hp",
        ["Hizlanma"] = a => $"{a.SifirYuz:N1} sn",
        ["MenzilYazi"] = a => a.Menzil > 0 ? $"{a.Menzil:N0} km" : "–",
        ["Uretim"] = a => a.UretimYeri == "" ? "Üretim: –" : $"Üretim: {a.UretimYeri}",
        ["FiyatYazi"] = a => $"₺ {a.Fiyat:N0}",
        ["Kunye"] = a => a.FotografKunyesi == "" ? "Fotoğraf yok" : $"Foto: {a.FotografKunyesi}",
        ["Dugme"] = a => Uygulama.Karsilastirma.Contains(a.Id) ? "✓ Eklendi" : "Karşılaştır"
    };

    private const string Sablon = """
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
            <div class='fiyatlar'><div class='fiyat'>${FiyatYazi}</div><div class='ornek'>örnek</div></div>
            <div class='dugmeler'><div id='marka' class='dugme'>Marka</div><div id='karsilastir' class='dugme altin'>${Dugme}</div></div>
          </div>
        </div>
        """;

    private readonly TileView _gorunum;

    public event Action<string>? MarkaIstendi;
    public event Action<int>? KarsilastirIstendi;

    public AracKartlari()
    {
        _gorunum = new TileView(this);
        MainView = _gorunum;
        var g = _gorunum;
        g.OptionsTiles.Orientation = Orientation.Vertical;
        g.OptionsTiles.Padding = new Padding(0);
        g.OptionsTiles.HorizontalContentAlignment = HorzAlignment.Near;
        g.OptionsTiles.VerticalContentAlignment = VertAlignment.Top;
        g.OptionsTiles.ItemBorderVisibility = DevExpress.XtraEditors.TileItemBorderVisibility.Never;
        g.FocusBorderColor = Color.Transparent;

        foreach (var ad in Yazilar.Keys) g.Columns.AddVisible(ad).UnboundDataType = typeof(string);
        g.Columns.AddVisible("Foto").UnboundDataType = typeof(Image);
        g.CustomUnboundColumnData += VeriVer;
        g.HtmlElementMouseClick += (_, e) =>
        {
            if (g.GetRow(e.RowHandle) is not Arac a) return;
            if (e.ElementId == "marka") MarkaIstendi?.Invoke(a.Marka);
            else if (e.ElementId == "karsilastir") KarsilastirIstendi?.Invoke(a.Id);
        };

        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
        Uygulama.KarsilastirmaDegisti += DugmeleriYenile;
        TemaDegisti(null, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
            Uygulama.KarsilastirmaDegisti -= DugmeleriYenile;
        }
        base.Dispose(disposing);
    }

    public void Goster(List<Arac> araclar)
    {
        DataSource = araclar;
        _gorunum.FocusedRowHandle = 0;
    }

    private void VeriVer(object gonderen, CustomColumnDataEventArgs e)
    {
        if (!e.IsGetData || e.Row is not Arac a) return;
        e.Value = e.Column.FieldName == "Foto"
            ? Resimler.Kucuk(a, LogicalToDeviceUnits(368), LogicalToDeviceUnits(207))
            : Yazilar[e.Column.FieldName](a);
    }

    private void DugmeleriYenile() => _gorunum.RefreshData();

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        KartBoyunuAyarla();
    }

    /// <summary>Genişliğe sığan sütun sayısı bulunur, kartlar satırı tam dolduracak kadar genişletilir.</summary>
    private void KartBoyunuAyarla()
    {
        if (_gorunum is null || Width == 0) return;
        var genislik = Width * 96 / DeviceDpi - 24; // 24: kaydırma çubuğu
        var sutun = Math.Max(1, (genislik + Aralik) / (EnAzGenislik + Aralik));
        var kart = (genislik - (sutun - 1) * Aralik) / sutun;
        var foto = kart * 9 / 16;
        _gorunum.OptionsTiles.ColumnCount = sutun;
        _gorunum.OptionsTiles.IndentBetweenItems = Aralik;
        _gorunum.OptionsTiles.ItemSize = new Size(kart, foto + GovdeYuksekligi); // ekran ölçeğini DevExpress kendisi uygular
        _gorunum.TileHtmlTemplate.Set(Sablon, Stil(kart, foto));
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        _gorunum.Appearance.EmptySpace.BackColor = Tema.Renk("Zemin");
        KartBoyunuAyarla();
    }

    private static string Stil(int genislik, int fotoYuksekligi) => $$"""
        .kart { width: {{genislik - 2}}px; height: {{fotoYuksekligi + GovdeYuksekligi - 2}}px; display: flex; flex-direction: column; background-color: {{Renkler.Kod("Yuzey")}}; border: 1px solid {{Renkler.Kod("Cizgi2")}}; border-radius: 14px; overflow: hidden; font-family: 'Segoe UI'; }
        .foto { position: relative; width: 100%; height: {{fotoYuksekligi}}px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .resim { width: 100%; height: {{fotoYuksekligi}}px; object-fit: cover; border-radius: 13px 13px 0px 0px; }
        .kunye { position: absolute; left: 8px; bottom: 8px; padding: 2px 6px; border-radius: 4px; background-color: rgba(10,10,10,0.6); color: #F5F1E8; font-size: 10px; }
        .govde { padding: 14px 18px 16px 18px; display: flex; flex-direction: column; }
        .marka { font-size: 12px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .model { font-size: 21px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .soluk { font-size: 13px; color: {{Renkler.Kod("Soluk")}}; }
        .degerler { display: flex; flex-direction: row; margin: 10px 0px 10px 0px; }
        .deger { flex-grow: 1; flex-basis: 0px; padding: 7px 9px; border-radius: 8px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .orta { margin: 0px 6px 0px 6px; }
        .etiket { font-size: 11px; color: {{Renkler.Kod("Metin3")}}; }
        .sayi { font-size: 14px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .fiyatlar { display: flex; flex-direction: row; align-items: center; margin: 8px 0px 10px 0px; }
        .fiyat { font-size: 18px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .ornek { font-size: 11px; color: {{Renkler.Kod("Soluk")}}; margin-left: 6px; }
        .dugmeler { display: flex; flex-direction: row; }
        .dugme { padding: 7px 13px; margin-right: 6px; border-radius: 7px; border: 1px solid {{Renkler.Kod("Cizgi4")}}; font-size: 13px; color: {{Renkler.Kod("Metin2")}}; cursor: pointer; }
        .altin { border: 1px solid {{Renkler.Kod("VurguYazi")}}; color: {{Renkler.Kod("VurguYazi")}}; }
        .dugme:hover { background-color: {{Renkler.Kod("Yuzey3")}}; }
        """;
}
