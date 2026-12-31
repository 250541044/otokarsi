using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Üstte başlık ve arama, solda filtreler, sağda fotoğraflı araç kartları.</summary>
public class AramaEkrani : XtraUserControl
{
    private static readonly (string Ad, Siralama Deger)[] Siralamalar =
    [
        ("Önerilen", Siralama.Onerilen), ("Araç değeri: düşükten yükseğe", Siralama.FiyatArtan), ("Araç değeri: yüksekten düşüğe", Siralama.FiyatAzalan),
        ("Beygir: en güçlü", Siralama.Beygir), ("0-100: en hızlı", Siralama.Hizlanma), ("Menzil: en uzun", Siralama.Menzil)
    ];

    private readonly PanelControl _bant = Panel(DockStyle.Top, 172), _filtreler = Panel(DockStyle.Fill, 0);
    private readonly PanelControl _govde = Panel(DockStyle.Fill, 0);
    private readonly LabelControl _baslik = new() { Text = "Araç kataloğu" };
    private readonly SimpleButton _ilanlar = new() { Size = new Size(170, 42), Top = 26 };
    private readonly TextEdit _metin = new() { Dock = DockStyle.Fill };
    private readonly PanelControl _metinCercevesi = Panel(DockStyle.None, 48);
    private readonly ComboBoxEdit _marka = new(), _model = new(), _siralama = new();
    private readonly CipKutusu _ulke = new(), _kasa = new(), _yakit = new();
    private readonly SpinEdit _fiyatMin = new(), _fiyatMax = new(), _beygir = new(), _sifirYuz = new(), _menzil = new();
    private readonly LabelControl _altBaslik = new(), _sayi = new() { AllowHtmlString = true };
    private readonly LabelControl _bos = new() { AllowHtmlString = true, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Visible = false };
    private readonly AracKartlari _kartlar = new() { Dock = DockStyle.Fill };
    private readonly XtraScrollableControl _kaydirma = new() { Dock = DockStyle.Fill };
    private bool _dolduruluyor;

    public AramaEkrani(Action<string> markayiAc, Action<int> karsilastir, Action<Arac?> ilanlariAc)
    {
        _kartlar.MarkaIstendi += markayiAc;
        _kartlar.KarsilastirIstendi += karsilastir;
        _kartlar.IlanlarIstendi += ilanlariAc;
        Tema.AnaDugme(_ilanlar, "İlanlara git");
        _ilanlar.Click += (_, _) => ilanlariAc(null);

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1360, 760);
        _govde.Controls.AddRange([SonucAlani(), FiltrePaneli()]);
        Controls.Add(_govde);
        Controls.Add(Baslik());
        ResumeLayout(false);

        SecenekleriDoldur();
        Uygulama.AraclarDegisti += AraclarDegisti;
        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
        TemaDegisti(null, EventArgs.Empty);
        Ara();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Uygulama.AraclarDegisti -= AraclarDegisti;
            UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    /// <summary>Kartlardaki ilan sayılarını yeniler. Sayfa bekletilmez; bağlantı yoksa sayılar eski kalır.</summary>
    public async void IlanSayilariniYenile()
    {
        var db = Uygulama.Db;
        Dictionary<int, ModelIlanlari> ilanlar;
        try { ilanlar = await Task.Run(db.Ilanlar.ModelIlanlari).ConfigureAwait(false); }
        catch (BaglantiHatasi) { return; }
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() =>
        {
            if (db != Uygulama.Db) return; // bu sırada veritabanı değişti
            Uygulama.ModelIlanlari = ilanlar;
            _kartlar.IlanSayilariniYaz();
        });
    }

    public void MetinAra(string metin)
    {
        Temizle();
        _metin.Text = metin;
        _metin.Focus();
    }

    public void Temizle()
    {
        _dolduruluyor = true;
        _metin.EditValue = null;
        _marka.SelectedIndex = 0;
        _siralama.SelectedIndex = 0;
        foreach (var kutu in new[] { _ulke, _kasa, _yakit }) kutu.Temizle();
        foreach (var kutu in new[] { _fiyatMin, _fiyatMax, _beygir, _sifirYuz, _menzil }) kutu.EditValue = null;
        _dolduruluyor = false;
        Ara();
    }

    private void Ara()
    {
        if (_dolduruluyor) return;
        var sonuc = Uygulama.Araclar.Ara(new AracFiltre
        {
            Metin = _metin.Text,
            Marka = Kutular.Secim(_marka), Model = Kutular.Secim(_model),
            Ulkeler = SeciliUlkeler(), Kasalar = [.. _kasa.Secili], Yakitlar = [.. _yakit.Secili],
            FiyatMin = Sayi(_fiyatMin), FiyatMax = Sayi(_fiyatMax),
            BeygirMin = (int?)Sayi(_beygir), SifirYuzMax = (double?)Sayi(_sifirYuz), MenzilMin = (int?)Sayi(_menzil),
            Siralama = Siralamalar[_siralama.SelectedIndex].Deger
        });
        _kartlar.Goster(sonuc);
        _kartlar.Visible = sonuc.Count > 0;
        _bos.Visible = sonuc.Count == 0;
        _sayi.Text = $"<b>{sonuc.Count}</b> araç bulundu";
    }

    /// <summary>"Diğer Avrupa" düğmesi birden çok ülkeyi kapsar.</summary>
    private HashSet<string> SeciliUlkeler() =>
        Uygulama.Araclar.Ulkeler().Where(u => _ulke.Secili.Contains(MarkaListesi.GrupKodu(u))).ToHashSet();

    private void AraclarDegisti()
    {
        SecenekleriDoldur();
        Ara();
        if (Visible) IlanSayilariniYenile();
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        _bant.Appearance.BackColor = Tema.Renk("Bant");
        _filtreler.Appearance.BackColor = _kaydirma.Appearance.BackColor = Tema.Renk("Yuzey");
        _metinCercevesi.Appearance.BackColor = _metin.Properties.Appearance.BackColor = _metin.Properties.AppearanceFocused.BackColor = Tema.KutuRengi;
        _altBaslik.Appearance.ForeColor = Tema.Renk("Metin3");
    }

    // ---------- Yerleşim ----------

    /// <summary>İçerik geniş ekranda ortada, üst menüyle aynı hizada durur.</summary>
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_govde is null) return;
        var kenar = Tema.KenarBoslugu(this);
        _baslik.Left = _altBaslik.Left = _metinCercevesi.Left = kenar;
        _ilanlar.Left = Width - kenar - _ilanlar.Width;
        _govde.Padding = new Padding(kenar, LogicalToDeviceUnits(14), kenar - LogicalToDeviceUnits(24), 0);
    }

    private PanelControl Baslik()
    {
        _baslik.Top = 16;
        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 25F);
        _altBaslik.Top = 68;
        _altBaslik.Appearance.Font = new Font("Segoe UI", 11F);

        _metin.Properties.NullValuePrompt = "Marka, model veya kasa yaz. Örneğin: Corolla, elektrikli SUV, Togg";
        _metin.Properties.Appearance.Font = new Font("Segoe UI", 12F);
        _metin.Properties.AutoHeight = false;
        _metin.Properties.BorderStyle = BorderStyles.NoBorder;
        _metinCercevesi.Bounds = new Rectangle(32, 104, 640, 48);
        _metinCercevesi.Padding = new Padding(22, 3, 22, 3);
        Koseler.Yuvarla(_metinCercevesi, () => Tema.KutuRengi, () => Tema.AltinYazi, 24);
        _metinCercevesi.Controls.Add(_metin);
        _metin.EditValueChanged += (_, _) => Ara();
        _bant.Controls.AddRange([_baslik, _altBaslik, _ilanlar, _metinCercevesi]);
        return _bant;
    }

    private PanelControl SonucAlani()
    {
        _siralama.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _siralama.Properties.Items.AddRange(Siralamalar.Select(s => s.Ad).ToArray());
        _siralama.SelectedIndex = 0;
        _siralama.SelectedIndexChanged += (_, _) => Ara();
        _siralama.Properties.AutoHeight = false;
        _siralama.Bounds = new Rectangle(0, 8, 240, 36);
        _sayi.Location = new Point(2, 14);
        _sayi.Appearance.Font = new Font("Segoe UI", 12F);

        var ust = Panel(DockStyle.Top, 58);
        ust.Controls.AddRange([_sayi, _siralama]);
        ust.SizeChanged += (_, _) => _siralama.Left = ust.Width - _siralama.Width - LogicalToDeviceUnits(24);

        _bos.Text = "<size=16><b>Bu filtrelere uyan araç yok</b></size><br><br>Bir iki filtreyi kaldırmayı ya da değer aralığını genişletmeyi dene.";
        _bos.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _bos.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        var alan = Panel(DockStyle.Fill, 0);
        alan.Padding = new Padding(20, 0, 0, 0);
        alan.Controls.AddRange([_kartlar, _bos, ust]);
        return alan;
    }

    private PanelControl FiltrePaneli()
    {
        const int sol = 20, genislik = 262;
        var y = 16;

        Kutular.Liste(_marka, [Kutular.TumMarkalar], 14);
        Kutular.ModeliMarkayaBagla(_marka, _model);
        _model.SelectedIndexChanged += (_, _) => Ara();
        _marka.SelectedIndexChanged += (_, _) => Ara();
        SayiKutusu(_fiyatMin, 100_000, 100_000_000, "₺ {0:N0}", "En az");
        SayiKutusu(_fiyatMax, 100_000, 100_000_000, "₺ {0:N0}", "En çok");
        SayiKutusu(_beygir, 10, 2000, "En az {0:N0} hp", "En az beygir");
        SayiKutusu(_sifirYuz, 0.5m, 30, "En çok {0:N1} sn", "0-100 en çok");
        SayiKutusu(_menzil, 50, 1500, "En az {0:N0} km", "En az elektrikli menzil");
        foreach (var kutu in new[] { _ulke, _kasa, _yakit }) kutu.SecimDegisti += Ara;
        var temizle = new SimpleButton { Text = "Filtreleri temizle" };
        temizle.Click += (_, _) => Temizle();

        Yerlestir("Marka ve model", 36, _marka);
        Yerlestir(null, 36, _model);
        Yerlestir("Markanın ülkesi", 186, _ulke);
        Yerlestir("Kasa tipi", 150, _kasa);
        Yerlestir("Yakıt", 76, _yakit);
        Yerlestir("Araç değeri (örnek)", 36, _fiyatMin, _fiyatMax);
        Yerlestir("Teknik değerler", 36, _beygir);
        Yerlestir(null, 36, _sifirYuz);
        Yerlestir(null, 36, _menzil);
        Yerlestir(null, 38, temizle);

        _filtreler.Controls.Add(_kaydirma);
        _filtreler.Padding = new Padding(4, 12, 4, 12);
        Koseler.Yuvarla(_filtreler, () => Tema.Renk("Yuzey"));
        var cerceve = Panel(DockStyle.Left, 0);
        cerceve.Width = 316;
        cerceve.Padding = new Padding(0, 0, 0, 16);
        cerceve.Controls.Add(_filtreler);
        return cerceve;

        // Kutuları alt alta dizer; aynı satıra verilenler genişliği paylaşır
        void Yerlestir(string? baslik, int yukseklik, params Control[] kutular)
        {
            if (baslik is not null)
            {
                var etiket = new LabelControl { Text = baslik, Location = new Point(sol, y) };
                etiket.Appearance.Font = new Font("Segoe UI Semibold", 10F);
                _kaydirma.Controls.Add(etiket);
                y += 26;
            }
            var en = (genislik - 8 * (kutular.Length - 1)) / kutular.Length;
            for (var i = 0; i < kutular.Length; i++)
            {
                if (kutular[i] is BaseEdit duzenleyici) duzenleyici.Properties.AutoHeight = false;
                kutular[i].Bounds = new Rectangle(sol + i * (en + 8), y, en, yukseklik);
                _kaydirma.Controls.Add(kutular[i]);
            }
            y += yukseklik + 14;
        }
    }

    private static PanelControl Panel(DockStyle yer, int yukseklik) => new() { Dock = yer, Height = yukseklik, BorderStyle = BorderStyles.NoBorder };

    private void SayiKutusu(SpinEdit kutu, decimal artis, decimal enCok, string bicim, string ipucu)
    {
        Kutular.Sayi(kutu, artis, enCok, bicim);
        kutu.Properties.AllowNullInput = DefaultBoolean.True;
        kutu.Properties.NullValuePrompt = ipucu;
        kutu.EditValue = null;
        kutu.EditValueChanged += (_, _) => Ara();
    }

    // ---------- Seçenekler ----------

    private void SecenekleriDoldur()
    {
        _dolduruluyor = true;
        var d = Uygulama.Araclar;
        _altBaslik.Text = $"{d.Hepsi.Count} modelin teknik bilgileri. Bunlar ilan değildir, kiralık araçlar İlanlar sayfasındadır.";
        Kutular.Doldur(_marka, [Kutular.TumMarkalar, .. d.Markalar()]);

        if (_ulke.HtmlImages is null)
        {
            var bayraklar = new ImageCollection { ImageSize = new Size(60, 40) };
            foreach (var g in MarkaListesi.Gruplar) bayraklar.AddImage(Resimler.Yukle(MarkaListesi.BayrakYolu(g.Kod)), g.Kod);
            _ulke.HtmlImages = bayraklar;
        }
        _ulke.Doldur(MarkaListesi.Gruplar.Select(g => new CipKutusu.Cip(g.Kod, g.Ad, d.Hepsi.Count(a => MarkaListesi.GrupKodu(a.Ulke) == g.Kod), g.Kod)));
        _kasa.Doldur(d.Kasalar().Select(k => new CipKutusu.Cip(k, k, d.Hepsi.Count(a => a.Kasa == k))).OrderByDescending(c => c.Sayi));
        _yakit.Doldur(d.Yakitlar().Select(k => new CipKutusu.Cip(k, k, d.Hepsi.Count(a => a.Yakitlar.Contains(k)))));
        _dolduruluyor = false;
    }

    private static decimal? Sayi(SpinEdit kutu) => kutu.EditValue is null or DBNull ? null : kutu.Value;
}
