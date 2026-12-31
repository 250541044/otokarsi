using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Grid;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Karşılaştırmadaki bir araç: üstte seçim kutusu, altında fotoğraflı kart. Araç yoksa "+ Araç ekle" kutusu.</summary>
public class AracSutunu : XtraUserControl
{
    private const string BosSablon = "<div id='ekle' class='bos'><div class='arti'>+</div><div>Araç ekle</div></div>";

    private const string Sablon = """
        <div class='kart'>
          <div class='foto'><img class='resim' src='${Foto}'/><div class='kunye'>${Kunye}</div></div>
          <div class='govde'>
            <div class='yazilar'><div class='marka'>${Marka}</div><div class='model'>${Model}</div><div class='fiyat'>${Fiyat}</div></div>
            <div id='cikar' class='dugme'>Çıkar</div>
          </div>
        </div>
        """;

    private readonly HtmlContentControl _kart = new() { Dock = DockStyle.Fill, AutoScroll = false, AllowContentSelection = DefaultBoolean.False };
    private Arac? _arac;

    public SearchLookUpEdit Secim { get; } = new() { Dock = DockStyle.Top };

    public AracSutunu()
    {
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Padding = new Padding(8, 0, 8, 12);

        var p = Secim.Properties;
        p.ValueMember = nameof(Arac.Id);
        p.DisplayMember = nameof(Arac.TamAd);
        p.NullText = "";
        p.NullValuePrompt = "Araç seç";
        p.AllowNullInput = DefaultBoolean.True;
        p.ShowClearButton = false;
        p.ShowAddNewButton = false;
        var liste = (GridView)p.PopupView;
        liste.OptionsView.ShowGroupPanel = false;
        liste.OptionsView.ShowIndicator = false;
        liste.Columns.AddVisible(nameof(Arac.TamAd), "Araç").Width = 200;
        liste.Columns.AddVisible(nameof(Arac.Kasa), "Kasa").Width = 90;
        liste.Columns.AddVisible(nameof(Arac.YakitMetni), "Yakıt").Width = 120;

        _kart.ElementMouseClick += (_, e) =>
        {
            if (e.ElementId == "cikar") Secim.EditValue = null;
            else if (e.ElementId == "ekle") Secim.ShowPopup();
        };
        Controls.Add(_kart);
        Controls.Add(new PanelControl { Dock = DockStyle.Top, Height = 8, BorderStyle = BorderStyles.NoBorder });
        Controls.Add(Secim);
        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
        base.Dispose(disposing);
    }

    public void Goster(Arac? arac)
    {
        _arac = arac;
        Secim.Properties.DataSource = Uygulama.Araclar.Hepsi;
        Secim.EditValue = arac?.Id;
        Ciz();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Ciz();
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => Ciz();

    private void Ciz()
    {
        if (_kart.Width < 50 || _kart.Height < 50) return;
        int genislik = _kart.Width * 96 / DeviceDpi, fotoYuksekligi = _kart.Height * 96 / DeviceDpi - 96;
        _kart.DataContext = _arac is null ? null : new
        {
            Foto = Resimler.Kucuk(_arac, LogicalToDeviceUnits(genislik), LogicalToDeviceUnits(fotoYuksekligi)),
            Kunye = Dil.Cevir(_arac.FotografKunyesi == "" ? "Fotoğraf yok" : $"Foto: {_arac.FotografKunyesi}"),
            Marka = _arac.Marka.ToUpperInvariant(),
            _arac.Model,
            Fiyat = $"₺ {_arac.Fiyat:N0}"
        };
        _kart.HtmlTemplate.Set(Dil.SablonCevir(_arac is null ? BosSablon : Sablon), Stil(genislik, fotoYuksekligi));
    }

    // Çerçeve kalınlığı ölçüye eklendiği için kutular o kadar küçük tutulur, yoksa sağ ve alt çizgi kesilir
    private static string Stil(int genislik, int fotoYuksekligi) => $$"""
        .kart { width: {{genislik - 2}}px; height: {{fotoYuksekligi + 94}}px; display: flex; flex-direction: column; background-color: {{Renkler.Kod("Yuzey")}}; border: 1px solid {{Renkler.Kod("Cizgi2")}}; border-radius: 14px; overflow: hidden; font-family: 'Segoe UI'; }
        .foto { position: relative; width: 100%; height: {{fotoYuksekligi}}px; background-color: {{Renkler.Kod("Yuzey3")}}; }
        .resim { width: 100%; height: {{fotoYuksekligi}}px; object-fit: cover; border-radius: 13px 13px 0px 0px; }
        .kunye { position: absolute; left: 8px; bottom: 8px; padding: 2px 6px; border-radius: 4px; background-color: rgba(10,10,10,0.6); color: #F5F1E8; font-size: 10px; }
        .govde { display: flex; flex-direction: row; align-items: center; padding: 10px 18px; }
        .yazilar { flex-grow: 1; display: flex; flex-direction: column; }
        .marka { font-size: 12px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("VurguYazi")}}; }
        .model { font-size: 20px; font-family: 'Segoe UI Semibold'; color: {{Renkler.Kod("Metin")}}; }
        .fiyat { font-size: 14px; color: {{Renkler.Kod("Metin3")}}; }
        .dugme { padding: 7px 13px; border-radius: 7px; border: 1px solid {{Renkler.Kod("Cizgi4")}}; font-size: 13px; color: {{Renkler.Kod("Metin2")}}; cursor: pointer; }
        .dugme:hover { background-color: {{Renkler.Kod("Yuzey3")}}; }
        .bos { width: {{genislik - 4}}px; height: {{fotoYuksekligi + 92}}px; display: flex; flex-direction: column; align-items: center; justify-content: center; border: 2px dashed {{Renkler.Kod("Cizgi4")}}; border-radius: 14px; font-family: 'Segoe UI'; font-size: 15px; color: {{Renkler.Kod("Metin2")}}; cursor: pointer; }
        .bos:hover { border: 2px dashed {{Renkler.Kod("VurguYazi")}}; }
        .arti { font-size: 34px; color: {{Renkler.Kod("VurguYazi")}}; }
        """;
}
