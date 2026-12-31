using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraTab;
using OtoKarsi.Pencereler;

namespace OtoKarsi.Ekranlar;

/// <summary>Araç listesi, kurum başvuruları, kullanıcılar, veritabanı bağlantısı, yapay zekâ ve Google girişi ayarları. Yalnızca yönetici görür.</summary>
public class YonetimEkrani : XtraUserControl
{
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private readonly LabelControl _baslik = new() { Text = "Yönetim", Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 66 };
    private readonly TextEdit _metin = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _ekle = Dugme(""), _duzenle = Dugme("Düzenle"), _sil = Dugme("Sil");
    private readonly AracTablosu _tablo = new() { Dock = DockStyle.Fill };
    private readonly KurumListesi _kurumlar = new() { Dock = DockStyle.Fill };
    private readonly KullaniciListesi _kullanicilar = new() { Dock = DockStyle.Fill };
    private readonly AyarBolumu _veritabani = new VeritabaniAyari { Dock = DockStyle.Fill }, _yapayZeka = new YapayZekaAyari { Dock = DockStyle.Fill },
        _google = new GoogleAyari { Dock = DockStyle.Fill };

    public YonetimEkrani()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1130, 800);

        Tema.AnaDugme(_ekle, "Yeni araç");
        _metin.Properties.NullValuePrompt = "Listede ara";
        var serit = new TableLayoutPanel { Dock = DockStyle.Top, Height = 46, ColumnCount = 4, RowCount = 1 };
        serit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 3; i++) serit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        serit.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        serit.Controls.Add(_metin, 0, 0);
        serit.Controls.Add(_ekle, 1, 0);
        serit.Controls.Add(_duzenle, 2, 0);
        serit.Controls.Add(_sil, 3, 0);

        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 25F);
        var araclar = new XtraTabPage { Text = "Araçlar", Padding = new Padding(0, 10, 0, 0) };
        araclar.Controls.AddRange([_tablo, serit]);
        var kurumlar = new XtraTabPage { Text = "Kurumlar", Padding = new Padding(0, 10, 0, 0) };
        kurumlar.Controls.Add(_kurumlar);
        _kurumlar.BekleyenDegisti += sayi => kurumlar.Text = sayi == 0 ? "Kurumlar" : $"Kurumlar ({sayi} onay bekliyor)";
        var kullanicilar = new XtraTabPage { Text = "Kullanıcılar", Padding = new Padding(0, 10, 0, 0) };
        kullanicilar.Controls.Add(_kullanicilar);
        var sekmeler = new XtraTabControl { Dock = DockStyle.Fill };
        var veritabani = new XtraTabPage { Text = "Veritabanı", Padding = new Padding(0, 10, 0, 0) };
        veritabani.Controls.Add(_veritabani);
        var yapayZeka = new XtraTabPage { Text = "Yapay zekâ", Padding = new Padding(0, 10, 0, 0) };
        yapayZeka.Controls.Add(_yapayZeka);
        var google = new XtraTabPage { Text = "Google girişi", Padding = new Padding(0, 10, 0, 0) };
        google.Controls.Add(_google);
        sekmeler.TabPages.AddRange([araclar, kurumlar, kullanicilar, veritabani, yapayZeka, google]);
        _icerik.Controls.AddRange([sekmeler, _baslik]);
        Controls.Add(_icerik);
        ResumeLayout(false);

        _metin.EditValueChanged += (_, _) => Listele();
        _ekle.Click += (_, _) => FormuAc(new Arac());
        _duzenle.Click += (_, _) => SeciliyiDuzenle();
        _sil.Click += (_, _) => SeciliyiSil();
        _tablo.Gorunum.RowClick += (_, e) => { if (e.Clicks == 2) SeciliyiDuzenle(); };
        Uygulama.AraclarDegisti += Listele;
        Listele();
    }

    /// <summary>Sayfa her açıldığında yeni başvurular ve üyeler görünsün.</summary>
    public void Yenile()
    {
        _veritabani.Yenile();
        _yapayZeka.Yenile();
        _google.Yenile();
        _kurumlar.Listele();
        _kullanicilar.Listele();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_icerik is null) return;
        var kenar = Tema.KenarBoslugu(this);
        _icerik.Padding = new Padding(kenar, LogicalToDeviceUnits(10), kenar, LogicalToDeviceUnits(16));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Uygulama.AraclarDegisti -= Listele;
        base.Dispose(disposing);
    }

    private void Listele()
    {
        var araclar = Uygulama.Araclar.Ara(new AracFiltre { Metin = _metin.Text });
        _tablo.Goster(araclar);
        _duzenle.Enabled = _sil.Enabled = araclar.Count > 0;
    }

    private void SeciliyiDuzenle()
    {
        if (_tablo.Secili is { } arac) FormuAc(arac);
    }

    private void FormuAc(Arac arac)
    {
        using var form = new AracDuzenleForm(arac);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) Uygulama.AraclariYenile();
    }

    private void SeciliyiSil()
    {
        if (_tablo.Secili is not { } arac) return;
        var cevap = XtraMessageBox.Show(FindForm(), $"{arac.TamAd} silinsin mi? Bu işlem geri alınamaz.", "Aracı sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (cevap != DialogResult.Yes) return;
        try { Uygulama.Db.Araclar.Sil(arac.Id); }
        catch (KayitHatasi hata)
        {
            XtraMessageBox.Show(FindForm(), hata.Message, "Aracı sil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Uygulama.AraclariYenile();
    }

    private static SimpleButton Dugme(string yazi) => new() { Text = yazi, Dock = DockStyle.Fill };
}
