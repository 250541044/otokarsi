using System.Diagnostics;
using System.Windows.Forms.Integration;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraMap;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Araç kiralama ve elektrikli araç şarj yerlerinin haritası: OpenStreetMap'teki yerler ve yerini işaretleyen kurumlar.</summary>
public class RentACarEkrani : XtraUserControl
{
    private const string TumIller = "Bütün Türkiye";
    private const double SokakYakinligi = 16;
    private static readonly GeoPoint TurkiyeOrtasi = new(39.0, 35.3);

    private readonly PanelControl _bant = new() { Dock = DockStyle.Top, Height = 150, BorderStyle = BorderStyles.NoBorder };
    private readonly PanelControl _govde = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private readonly LabelControl _baslik = new() { Text = "Rent a car", Top = 14 };
    private readonly LabelControl _altBaslik = new() { Top = 64 };
    private readonly FlowLayoutPanel _filtreler = new() { Top = 98, Height = 44, WrapContents = false };
    private readonly ComboBoxEdit _il = new();
    private readonly TextEdit _ara = new();
    private readonly CheckEdit _kayitli = new() { Text = "Yalnızca otokarşı'ya kayıtlılar" };
    private readonly SimpleButton _isaretle = new() { Size = new Size(190, 42), Top = 26 }, _vazgec = new() { Text = "Vazgeç", Size = new Size(110, 42), Top = 26, Visible = false };
    private readonly KiralamaListesi _liste = new();
    private readonly MapControl _harita = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private readonly MapItemStorage _noktalar = new(), _igneler = new();
    private readonly IgneResmi _igne = new();
    private readonly HyperlinkLabelControl _kaynak;

    /// <summary>Bir yer türünün OpenStreetMap'ten gelen listesi ve durumu.</summary>
    private sealed class YerKaynagi(Func<IKiralamaYerleri> servis)
    {
        public IKiralamaYerleri Servis => servis();
        public IReadOnlyList<KiralamaYeri> Yerler { get; private set; } = [];
        public DateTime? Alindi { get; private set; }
        public bool Indiriliyor { get; set; }
        public bool Guncel => Alindi is { } an && DateTime.UtcNow - an < OsmYerleri.Gecerlilik;
        public void Al(YerListesi liste) => (Yerler, Alindi) = (liste.Yerler, liste.Alindi);
    }

    private readonly Dictionary<YerTuru, YerKaynagi> _kaynaklar = new()
    {
        [YerTuru.Kiralama] = new(() => Uygulama.KiralamaYerleri), [YerTuru.Sarj] = new(() => Uygulama.SarjYerleri)
    };
    private YerTuru _tur;
    private YerKaynagi Osm => _kaynaklar[_tur];

    private IReadOnlyList<KiralamaYeri> _kurumlar = [], _gorunen = [];
    private KiralamaYeri? _secili;
    private bool _doluyor, _acildi;
    /// <summary>Kurum kendi yerini işaretlerken seçtiği nokta. İşaretleme kapalıyken null.</summary>
    private Konum? _yeniYer;
    private bool _isaretleniyor;
    private Point _basilan;

    public RentACarEkrani()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 25F);
        _altBaslik.Appearance.Font = new Font("Segoe UI", 11F);
        Kutular.Liste(_il, [TumIller, .. Iller.Hepsi], 14);
        _ara.Properties.NullValuePrompt = "Ad, ilçe ya da sokak ara";
        foreach (var (kutu, genislik) in new (BaseEdit, int)[] { (_il, 200), (_ara, 260), (_kayitli, 270) })
        {
            kutu.Properties.AutoHeight = false;
            kutu.Size = new Size(genislik, 36);
            kutu.Margin = new Padding(0, 0, 10, 0);
            _filtreler.Controls.Add(kutu);
        }
        _bant.Controls.AddRange([_baslik, _altBaslik, _isaretle, _vazgec, _filtreler]);

        HaritayiKur();
        _kaynak = new HyperlinkLabelControl { Text = "Harita ve yerler © OpenStreetMap katkıda bulunanlar", Dock = DockStyle.Bottom, Padding = new Padding(0, 6, 0, 8) };
        _kaynak.Click += (_, _) => TarayicidaAc("https://www.openstreetmap.org/copyright");
        var sag = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
        sag.Controls.AddRange([_harita, _kaynak]);
        _govde.Controls.AddRange([sag, new ElementHost { Dock = DockStyle.Left, Width = 390, Child = _liste }]);
        Controls.AddRange([_govde, _bant]);
        Size = new Size(1360, 760);
        ResumeLayout(false);

        _il.SelectedIndexChanged += (_, _) => Listele(true);
        _kayitli.CheckedChanged += (_, _) => Listele(true);
        _ara.EditValueChanged += (_, _) => Listele(false);
        _isaretle.Click += (_, _) => IsaretleTiklandi();
        _vazgec.Click += (_, _) => IsaretlemeyiBitir();
        _liste.Secildi += y => Sec(y, true);
        _liste.TurSecildi += async t => await TuruAc(t);
        _liste.YolIstendi += y => TarayicidaAc(y.Konum.YolTarifi);
        _liste.SiteIstendi += y => TarayicidaAc(y.Site!);
        _liste.MesajIstendi += y => Pencereler.SohbetForm.Ac(FindForm()!, y.KurumId!.Value, y.Ad);
        _liste.IlanlarIstendi += y => IlanlarIstendi?.Invoke(y);
        Uygulama.HesapDegisti += HesapDegisti;
        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
        TemaDegisti(null, EventArgs.Empty);
    }

    /// <summary>Kayıtlı bir kurumun ilanları istenince haber verir.</summary>
    public event Action<KiralamaYeri>? IlanlarIstendi;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Uygulama.HesapDegisti -= HesapDegisti;
            UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
            _igne.Dispose();
        }
        base.Dispose(disposing);
    }

    // ---------- Veri ----------

    /// <summary>Kurumları veritabanından okur, OpenStreetMap listesi eskiyse internetten yeniler. Sayfa her açıldığında çağrılır.</summary>
    public async Task Yenile()
    {
        if (!_acildi) Odakla(null); // pencerenin boyu ilk kez şimdi belli
        _acildi = true;
        IsaretlemeyiBitir();
        var kaynak = Osm;
        if (kaynak.Alindi is null)
        {
            var kayitli = await Task.Run(kaynak.Servis.Kayitli);
            if (IsDisposed) return;
            if (kayitli is not null) kaynak.Al(kayitli);
        }
        Listele(false);
        // Ortak veritabanı uzaktadır: harita ve liste onu beklemeden görünür
        if (_tur == YerTuru.Kiralama)
        {
            var kurumlar = await Task.Run(KurumlariOku);
            if (IsDisposed) return;
            _kurumlar = kurumlar;
        }
        if (kaynak.Guncel || kaynak.Indiriliyor)
        {
            Listele(false);
            return;
        }
        kaynak.Indiriliyor = true;
        Listele(false);
        var yeni = await kaynak.Servis.Indir();
        kaynak.Indiriliyor = false;
        if (IsDisposed) return;
        if (yeni is not null) kaynak.Al(yeni);
        Listele(false);
    }

    /// <summary>Haritada rent a car ya da şarj yerlerini gösterir. Seçili il ve arama korunur.</summary>
    public async Task TuruAc(YerTuru tur)
    {
        _liste.TuruIsaretle(tur);
        if (_tur == tur) return;
        _tur = tur;
        _secili = null;
        _kayitli.Visible = tur == YerTuru.Kiralama;
        _baslik.Text = tur == YerTuru.Sarj ? "Elektrikli araç şarj yerleri" : "Rent a car";
        _ara.Properties.NullValuePrompt = Dil.Cevir(tur == YerTuru.Sarj ? "Ad, soket ya da sokak ara" : "Ad, ilçe ya da sokak ara");
        await Yenile();
    }

    private static List<KiralamaYeri> KurumlariOku()
    {
        var sayilar = Uygulama.Db.Ilanlar.Yayindakiler().CountBy(i => i.KurumId).ToDictionary();
        return Uygulama.Db.Hesaplar.Kurumlar().Where(k => k is { Onayli: true, Konum: not null })
            .Select(k => KiralamaYeri.KurumdanYap(k, sayilar.GetValueOrDefault(k.Id))).ToList();
    }

    private void Listele(bool haritayiOdakla)
    {
        if (_doluyor) return;
        var il = Kutular.Secim(_il);
        var sozcukler = AracDeposu.Sadelestir(_ara.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var yerler = _tur == YerTuru.Sarj ? Osm.Yerler : KurumlarVeOsm();
        _gorunen = yerler.Where(y => (il is null || y.Il == il)
            && (sozcukler.Length == 0 || sozcukler.All(AracDeposu.Sadelestir($"{y.Ad} {y.Il} {y.Adres} {y.Soketler}").Contains))).ToList();

        _doluyor = true;
        _liste.Goster(_gorunen, BosYazisi());
        _doluyor = false;
        NoktalariCiz();
        Sec(_gorunen.FirstOrDefault(y => y == _secili), false);
        if (haritayiOdakla) Odakla(il);
        AltBasligiYaz();
    }

    /// <summary>Kurumun kendi işaretlediği yer, aynı yerin OpenStreetMap kaydının önüne geçer.</summary>
    private IEnumerable<KiralamaYeri> KurumlarVeOsm() => _kayitli.Checked ? _kurumlar
        : _kurumlar.Concat(Osm.Yerler.Where(o => !_kurumlar.Any(k => k.Konum.Uzaklik(o.Konum) < 150 && AracDeposu.Sadelestir(k.Ad) == AracDeposu.Sadelestir(o.Ad))));

    private bool YalnizKayitlilar => _tur == YerTuru.Kiralama && _kayitli.Checked;

    private string BosYazisi() =>
        Osm.Indiriliyor ? "Yerler alınıyor…"
        : Osm.Yerler.Count == 0 && !YalnizKayitlilar ? "Yer listesi alınamadı. İnternetini denetleyip sayfayı yeniden aç."
        : YalnizKayitlilar && _kurumlar.Count == 0 ? "Henüz haritada yerini işaretleyen kurum yok."
        : "Burada kayıtlı yer bulunamadı. Başka bir il ya da ad dene.";

    private void AltBasligiYaz()
    {
        _altBaslik.Text = _isaretleniyor
            ? _yeniYer is null ? "Haritayı yakınlaştır ve işyerinin tam yerine tıkla." : "Yer doğruysa kaydet, değilse başka bir noktaya tıkla."
            : Osm.Indiriliyor && Osm.Yerler.Count == 0 ? "Yerler OpenStreetMap'ten alınıyor…"
            : $"{_gorunen.Count:N0} yer{(Osm.Alindi is { } an ? $" · Liste tarihi {an.ToLocalTime():d MMMM yyyy}, {(_tur == YerTuru.Sarj ? "gitmeden önce işletmenin uygulamasına bakmak iyi olur" : "gitmeden önce arayıp sormak iyi olur")}" : "")}";
    }

    // ---------- Harita ----------

    private void HaritayiKur()
    {
        // Yakınlık önce ayarlanır, yoksa bütün dünya boşuna yüklenir
        _harita.EnableAnimation = false; // canlandırma aradaki bütün yakınlıkları da indirir
        _harita.MaxZoomLevel = 19;
        _harita.ZoomLevel = 6;
        _harita.MinZoomLevel = 5;
        _harita.CenterPoint = TurkiyeOrtasi;
        var karolar = new OpenStreetMapDataProvider { TileUriTemplate = KaroSunucusu.AdresKalibi };
        karolar.WebRequest += (_, e) =>
        {
            if (!_harita.InvokeRequired) GorunumuBildir(); // harita sürüklenmiş ya da yakınlaşmış olabilir
            e.UserAgent = KaroSunucusu.ProgramAdi;
            // Bileşen isteği openstreetmap.org sayfasından geliyormuş gibi gösterir; masaüstü programlarında bu yasaktır
            e.Referer = null;
        };
        // Görülen yerler bilgisayarda saklanır: hem sunucu yorulmaz hem de internet yokken harita boş kalmaz
        karolar.CacheOptions.DiskFolder = Path.Combine(AppContext.BaseDirectory, "harita-onbellek");
        karolar.CacheOptions.DiskLimit = 200;
        karolar.CacheOptions.DiskExpireTime = TimeSpan.FromDays(30);
        _harita.Layers.Add(new ImageLayer { DataProvider = karolar });
        _harita.Layers.Add(new VectorItemsLayer { Data = _noktalar });
        _harita.Layers.Add(new VectorItemsLayer { Data = _igneler });
        _harita.SelectionMode = ElementSelectionMode.None;
        _harita.NavigationPanelOptions.ShowCoordinates = false;
        _harita.NavigationPanelOptions.ShowMilesScale = false;
        _harita.Paint += (_, _) => GorunumuBildir();
        _harita.HandleCreated += (_, _) => Tema.PaletiKoru();
        _harita.MapItemClick += (_, e) =>
        {
            if (!_isaretleniyor && e.Item.Tag is KiralamaYeri yer) _liste.Sec(yer);
        };
        _harita.MouseDown += (_, e) => _basilan = e.Location;
        _harita.MouseUp += HaritayaTiklandi;
    }

    private void NoktalariCiz()
    {
        _noktalar.Items.BeginUpdate();
        _noktalar.Items.Clear();
        var yesil = Tema.Renk("Musait");
        var sarj = _tur == YerTuru.Sarj;
        // Kayıtlı kurumlar büyük ve en üstte çizilir
        foreach (var yer in _gorunen.Reverse())
        {
            var nokta = new MapDot
            {
                Location = Nokta(yer.Konum), Size = yer.Kayitli ? 20 : 13, Tag = yer, ToolTipPattern = "{ad}",
                Fill = sarj ? yesil : yer.Kayitli ? Tema.Altin : Tema.AltinUstu, Stroke = sarj || yer.Kayitli ? Tema.AltinUstu : Tema.Altin, StrokeWidth = 2,
                HighlightedFill = Tema.AltinAcik, HighlightedStroke = Tema.AltinUstu
            };
            nokta.Attributes.Add(new MapItemAttribute { Name = "ad", Type = typeof(string), Value = yer.Ad });
            _noktalar.Items.Add(nokta);
        }
        _noktalar.Items.EndUpdate();
    }

    private void Sec(KiralamaYeri? yer, bool yaklas)
    {
        if (_doluyor) return;
        _secili = yer;
        _doluyor = true;
        _liste.Sec(yer);
        _doluyor = false;
        IgneyiKoy(_isaretleniyor ? _yeniYer : yer?.Konum);
        if (!yaklas || yer is null) return;
        _harita.SetCenterPoint(Nokta(yer.Konum), false);
        if (_harita.ZoomLevel < SokakYakinligi - 1) _harita.Zoom(SokakYakinligi, false);
        GorunumuBildir();
    }

    private void IgneyiKoy(Konum? konum)
    {
        _igneler.Items.Clear();
        if (konum is not { } k) return;
        // İğnenin ucu tam noktayı gösterir
        _igneler.Items.Add(new MapCustomElement
        {
            Location = Nokta(k), Image = _igne.Ver(DeviceDpi), RenderOrigin = new MapPoint(0.5, 1), Padding = new Padding(0),
            BackgroundDrawingMode = ElementState.None, IsHitTestVisible = false, UseAnimation = false
        });
    }

    /// <summary>Seçilen ildeki yerleri, il seçilmemişse bütün Türkiye'yi gösterir.</summary>
    private void Odakla(string? il)
    {
        if (il is null)
        {
            Sigdir(new Konum(42.1, 25.7), new Konum(35.8, 44.8), 0.02);
            return;
        }
        var k = _gorunen.Select(y => y.Konum).ToList();
        if (k.Count < 2)
        {
            var merkez = k.Count == 1 ? k[0] : new Konum(SehirOnerisi.Sehirler[il].Enlem, SehirOnerisi.Sehirler[il].Boylam);
            _harita.Zoom(k.Count == 1 ? 14 : 11, false);
            _harita.SetCenterPoint(Nokta(merkez), false);
            GorunumuBildir();
            return;
        }
        // Yerler yan yanaysa harita tek binaya yakınlaşmasın diye en az 3-4 kilometrelik bölüm gösterilir
        const double pay = 0.015;
        Sigdir(new Konum(k.Max(n => n.Enlem) + pay, k.Min(n => n.Boylam) - pay), new Konum(k.Min(n => n.Enlem) - pay, k.Max(n => n.Boylam) + pay), 0.1);
    }

    private void Sigdir(Konum solUst, Konum sagAlt, double kenar)
    {
        _harita.ZoomToRegion(Nokta(solUst), Nokta(sagAlt), kenar, false);
        GorunumuBildir();
    }

    /// <summary>Ekranda görünen bölümün parçaları önce yüklensin diye aracıya haber verir.</summary>
    private void GorunumuBildir()
    {
        if (_harita.Width < 10 || _harita.Height < 10) return;
        var a = (GeoPoint)_harita.ScreenPointToCoordPoint(Point.Empty);
        var b = (GeoPoint)_harita.ScreenPointToCoordPoint(new Point(_harita.Width, _harita.Height));
        KaroSunucusu.Gorunen(new Konum(a.Latitude, a.Longitude), new Konum(b.Latitude, b.Longitude));
    }

    private static GeoPoint Nokta(Konum k) => new(k.Enlem, k.Boylam);

    // ---------- Kurumun kendi yeri ----------

    private void HesapDegisti()
    {
        if (_isaretleniyor) IsaretlemeyiBitir();
        else DugmeleriYenile();
    }

    private void IsaretleTiklandi()
    {
        if (!_isaretleniyor)
        {
            _isaretleniyor = true;
            _yeniYer = null;
            IgneyiKoy(null);
            DugmeleriYenile();
            AltBasligiYaz();
            return;
        }
        if (_yeniYer is not { } yer || Uygulama.Hesap is not KurumHesabi kurum) return;
        try { Uygulama.Db.Hesaplar.KonumKaydet(kurum.Id, yer); }
        catch (KayitHatasi hata)
        {
            Kutucuk.Goster(FindForm(), hata.Message, "Yerimi işaretle", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Uygulama.HesabiTazele();
        _kurumlar = KurumlariOku();
        IsaretlemeyiBitir();
        _il.SelectedIndex = 0;
        Listele(false);
        _liste.Sec(_gorunen.FirstOrDefault(y => y.KurumId == kurum.Id));
        Kutucuk.Goster(FindForm(), Uygulama.Hesap is KurumHesabi { Onayli: true } ? "Yerin kaydedildi. Artık herkes haritada görebilir."
            : "Yerin kaydedildi. Yönetici kurumunu onaylayınca haritada görünecek.", "Yerimi işaretle", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void HaritayaTiklandi(object? gonderen, MouseEventArgs e)
    {
        // Haritayı sürüklemek tıklama sayılmaz
        var oynama = LogicalToDeviceUnits(4);
        if (!_isaretleniyor || e.Button != MouseButtons.Left || Math.Abs(e.X - _basilan.X) > oynama || Math.Abs(e.Y - _basilan.Y) > oynama) return;
        if (_harita.CalcHitInfo(e.Location).InUIElement) return;
        var nokta = (GeoPoint)_harita.ScreenPointToCoordPoint(e.Location);
        YeniYeriSec(new Konum(nokta.Latitude, nokta.Longitude));
    }

    private void YeniYeriSec(Konum yer)
    {
        _yeniYer = yer;
        IgneyiKoy(yer);
        DugmeleriYenile();
        AltBasligiYaz();
    }

    private void IsaretlemeyiBitir()
    {
        _isaretleniyor = false;
        _yeniYer = null;
        IgneyiKoy(_secili?.Konum);
        DugmeleriYenile();
        AltBasligiYaz();
    }

    private void DugmeleriYenile()
    {
        var kurum = Uygulama.Hesap as KurumHesabi;
        _isaretle.Visible = kurum is not null && _tur == YerTuru.Kiralama;
        _vazgec.Visible = _isaretleniyor;
        _isaretle.Enabled = !_isaretleniyor || _yeniYer is not null;
        Tema.AnaDugme(_isaretle, _isaretleniyor ? "Yerimi kaydet" : kurum?.Konum is null ? "Yerimi işaretle" : "Yerimi değiştir");
    }

    // ---------- Görünüm ----------

    /// <summary>Yalnızca http ve https adresleri açılır; site adresleri internetten geldiği için denetlenir.</summary>
    private void TarayicidaAc(string adres)
    {
        if (!Uri.TryCreate(adres, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception)
        {
            Kutucuk.Goster(FindForm(), "Tarayıcı açılamadı.", "Rent a car", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        _bant.Appearance.BackColor = _filtreler.BackColor = Tema.Renk("Bant");
        _altBaslik.Appearance.ForeColor = Tema.Renk("Metin3");
        _kaynak.Appearance.LinkColor = _kaynak.Appearance.VisitedColor = Tema.AltinYazi;
        _harita.BackColor = Tema.Renk("Yuzey3");
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_filtreler is null || _filtreler.Controls.Count == 0) return; // sayfa henüz kuruluyor
        var kenar = Tema.KenarBoslugu(this);
        _baslik.Left = _altBaslik.Left = _filtreler.Left = kenar;
        _filtreler.Width = Width - 2 * kenar;
        _isaretle.Left = Width - kenar - _isaretle.Width;
        _vazgec.Left = _isaretle.Left - LogicalToDeviceUnits(10) - _vazgec.Width;
        _govde.Padding = new Padding(kenar, LogicalToDeviceUnits(16), kenar, 0);
    }
}
