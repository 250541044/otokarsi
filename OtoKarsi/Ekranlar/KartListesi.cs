using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Tile;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Fotoğraflı kart listesi (DevExpress TileView, HTML/CSS şablonu). Araç ve ilan kartları bundan türer.</summary>
public abstract class KartListesi<T> : GridControl where T : class
{
    private const int EnAzGenislik = 280, Aralik = 16;

    private readonly TileView _gorunum;

    /// <summary>Kartta görünen yazılar; şablonda ${Ad} biçiminde kullanılır. Ad, sınıfın bir özelliğiyle aynı olmamalı.</summary>
    protected abstract IReadOnlyDictionary<string, Func<T, string>> Yazilar { get; }
    protected abstract string Sablon { get; }
    /// <summary>Kartın fotoğraf altında kalan bölümünün yüksekliği.</summary>
    protected abstract int GovdeYuksekligi { get; }
    protected virtual string EkStil => "";

    /// <summary>Fotoğraf henüz hazır değilse null döner, hazır olunca verilen işi çağırır.</summary>
    protected abstract Image? Foto(T kayit, int genislik, int yukseklik, Action hazir);
    /// <summary>Karta tıklanınca çağrılır. Bir düğmeye denk gelmediyse öğe boştur.</summary>
    protected abstract void Tiklandi(T kayit, string oge);

    protected KartListesi()
    {
        _gorunum = new TileView(this);
        MainView = _gorunum;
        var g = _gorunum;
        g.OptionsTiles.Orientation = Orientation.Vertical;
        g.OptionsTiles.Padding = new Padding(0);
        g.OptionsTiles.HorizontalContentAlignment = HorzAlignment.Near;
        g.OptionsTiles.VerticalContentAlignment = VertAlignment.Top;
        g.OptionsTiles.ItemBorderVisibility = TileItemBorderVisibility.Never;
        g.FocusBorderColor = Color.Transparent;

        foreach (var ad in Yazilar.Keys) g.Columns.AddVisible(ad).UnboundDataType = typeof(string);
        g.Columns.AddVisible("Foto").UnboundDataType = typeof(Image);
        g.CustomUnboundColumnData += VeriVer;
        g.HtmlElementMouseClick += (_, e) =>
        {
            if (g.GetRow(e.RowHandle) is T kayit) Tiklandi(kayit, e.ElementId ?? "");
        };

        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
        TemaDegisti(null, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
        base.Dispose(disposing);
    }

    public void Goster(List<T> kayitlar)
    {
        DataSource = kayitlar;
        _gorunum.FocusedRowHandle = 0;
    }

    protected void YazilariYenile() => _gorunum.RefreshData();

    private void VeriVer(object gonderen, CustomColumnDataEventArgs e)
    {
        if (!e.IsGetData || e.Row is not T kayit) return;
        e.Value = e.Column.FieldName == "Foto"
            ? Foto(kayit, LogicalToDeviceUnits(368), LogicalToDeviceUnits(207), FotoHazir)
            : Dil.Cevir(Yazilar[e.Column.FieldName](kayit));
    }

    private int _cizilecek;

    /// <summary>Arka planda hazırlanan fotoğraflar tek tek değil, kısa aralıkla topluca çizilir.</summary>
    private async void FotoHazir()
    {
        if (Interlocked.Exchange(ref _cizilecek, 1) == 1) return;
        await Task.Delay(40).ConfigureAwait(false);
        _cizilecek = 0;
        try { if (IsHandleCreated) BeginInvoke(YazilariYenile); }
        catch (InvalidOperationException) { } // sayfa bu sırada kapandı
    }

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
        _gorunum.TileHtmlTemplate.Set(Dil.SablonCevir(Sablon), OrtakStil(kart, foto) + EkStil);
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        _gorunum.Appearance.EmptySpace.BackColor = Tema.Renk("Zemin");
        KartBoyunuAyarla();
    }

    private string OrtakStil(int genislik, int fotoYuksekligi) => $$"""
        .kart { width: {{genislik - 2}}px; height: {{fotoYuksekligi + GovdeYuksekligi - 2}}px; display: flex; flex-direction: column; background-color: {{Renkler.Kod("Yuzey")}}; border: 1px solid {{Renkler.Kod("Cizgi2")}}; border-radius: 14px; overflow: hidden; font-family: 'Segoe UI'; }
        .foto { position: relative; width: 100%; height: {{fotoYuksekligi}}px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .resim { width: 100%; height: {{fotoYuksekligi}}px; object-fit: cover; border-radius: 13px 13px 0px 0px; }
        .kunye { position: absolute; left: 8px; bottom: 8px; padding: 2px 6px; border-radius: 4px; background-color: rgba(10,10,10,0.6); color: #F5F1E8; font-size: 10px; }
        .govde { padding: 14px 18px 16px 18px; display: flex; flex-direction: column; }
        .marka { font-size: 12px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .model { font-size: 21px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .soluk { font-size: 13px; color: {{Renkler.Kod("Soluk")}}; }
        .fiyat { font-size: 18px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .dugmeler { display: flex; flex-direction: row; }
        .dugme { padding: 7px 13px; margin-right: 6px; border-radius: 7px; border: 1px solid {{Renkler.Kod("Cizgi4")}}; font-size: 13px; color: {{Renkler.Kod("Metin2")}}; cursor: pointer; }
        .altin { border: 1px solid {{Renkler.Kod("VurguYazi")}}; color: {{Renkler.Kod("VurguYazi")}}; }
        .dugme:hover { background-color: {{Renkler.Kod("Yuzey3")}}; }

        """;
}
