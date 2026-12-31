using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Pencereler;

namespace OtoKarsi.Ekranlar;

/// <summary>Rent a car'ların kiralık araç ilanları. Kurum kendi ilanlarını da buradan yönetir.</summary>
public class IlanlarEkrani : XtraUserControl
{
    private const string TumSehirler = "Tüm şehirler";

    private static readonly (string Ad, IlanSiralama Deger)[] Siralamalar =
    [
        ("En yeni", IlanSiralama.Yeni), ("Fiyat: düşükten yükseğe", IlanSiralama.FiyatArtan), ("Fiyat: yüksekten düşüğe", IlanSiralama.FiyatAzalan),
        ("Kilometre: en az", IlanSiralama.KilometreArtan)
    ];

    private readonly PanelControl _bant = new() { Dock = DockStyle.Top, Height = 150, BorderStyle = BorderStyles.NoBorder };
    private readonly PanelControl _govde = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private readonly LabelControl _baslik = new() { Text = "İlanlar", Top = 14 };
    private readonly LabelControl _altBaslik = new() { Top = 64 };
    private readonly LabelControl _bos = new() { AllowHtmlString = true, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly SimpleButton _ornek = new() { Size = new Size(240, 44), Visible = false };
    private readonly SimpleButton _ver = new() { Size = new Size(150, 42), Top = 26 };
    private readonly FlowLayoutPanel _filtreler = new() { Top = 98, Height = 44, WrapContents = false };
    private readonly ComboBoxEdit _marka = new(), _model = new(), _sehir = new(), _siralama = new();
    private readonly SpinEdit _fiyat = new();
    private readonly CheckEdit _musait = new() { Text = "Yalnızca müsait" }, _benim = new() { Text = "Benim ilanlarım" }, _kurum = new() { Visible = false };
    private readonly IlanKartlari _kartlar = new() { Dock = DockStyle.Fill };
    private List<Ilan> _ilanlar = [], _benimkiler = [];
    private int _kurumId, _okuma;
    private bool _dolduruluyor, _okundu;

    public IlanlarEkrani()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 25F);
        _altBaslik.Appearance.Font = new Font("Segoe UI", 11F);
        Tema.AnaDugme(_ver, "İlan ver");
        _ver.Click += (_, _) => IlanVer();
        Tema.AnaDugme(_ornek, "Örnek ilanları yükle");
        _ornek.Click += (_, _) => OrnekleriYukle();
        Kutular.Liste(_marka, [Kutular.TumMarkalar], 14);
        Kutular.ModeliMarkayaBagla(_marka, _model);
        Kutular.Liste(_sehir, [TumSehirler], 14);
        Kutular.Liste(_siralama, Siralamalar.Select(s => s.Ad));
        Kutular.BosSayi(_fiyat, 250, 1_000_000, "En çok ₺ {0:N0} / gün", "En çok günlük fiyat");
        foreach (var kutu in new BaseEdit[] { _marka, _model, _sehir, _fiyat, _siralama, _musait, _benim, _kurum })
        {
            kutu.Properties.AutoHeight = false;
            kutu.Height = 36;
            kutu.Margin = new Padding(0, 0, 10, 0);
            kutu.EditValueChanged += (_, _) => Listele();
            _filtreler.Controls.Add(kutu);
        }
        _bos.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        _bos.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        _bos.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _bant.Controls.AddRange([_baslik, _altBaslik, _ver, _filtreler]);
        _govde.Controls.AddRange([_ornek, _kartlar, _bos]);
        Controls.AddRange([_govde, _bant]);
        Size = new Size(1360, 760);
        ResumeLayout(false);

        _kurum.CheckedChanged += (_, _) => _kurum.Visible = _kurum.Checked; // işareti kaldırınca bütün ilanlar döner
        _kartlar.IlanIstendi += IlaniAc;
        Uygulama.HesapDegisti += HesapDegisti;
        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
        TemaDegisti(null, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Uygulama.HesapDegisti -= HesapDegisti;
            UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    private void HesapDegisti()
    {
        if (Visible) Yenile(); // gizliyse sayfa açılınca zaten yenilenir
    }

    /// <summary>İlanları veritabanından yeniden okur. Sayfa her açıldığında çağrılır; okuma sürerken eldeki liste görünür, ekran beklemez.</summary>
    public async void Yenile()
    {
        KutulariDoldur();
        Listele();
        var (db, hesap, sira) = (Uygulama.Db, Uygulama.Hesap, ++_okuma);
        var (ilanlar, benimkiler, kurum) = await Task.Run(() => (db.Ilanlar.Yayindakiler(),
            hesap is KurumHesabi ? db.Ilanlar.KurumIlanlari(hesap.Id) : [], hesap is KurumHesabi ? db.Hesaplar.Getir(hesap.Id) : null));
        if (IsDisposed || sira != _okuma) return; // bu sırada yeniden istendi
        (_ilanlar, _benimkiler, _okundu) = (ilanlar, benimkiler, true);
        Uygulama.HesabiTazele(kurum); // onay bu sırada gelmiş olabilir
        Listele();
    }

    private void KutulariDoldur()
    {
        var kurumMu = Uygulama.Hesap is KurumHesabi;
        _dolduruluyor = true;
        _benim.Visible = kurumMu;
        if (!kurumMu) _benim.Checked = false;
        Kutular.Doldur(_marka, [Kutular.TumMarkalar, .. Uygulama.Araclar.Markalar()]);
        Kutular.Doldur(_sehir, [TumSehirler, .. Iller.Hepsi]);
        _dolduruluyor = false;
    }

    private void Listele()
    {
        if (_dolduruluyor) return;
        var kaynak = _benim.Checked && Uygulama.Hesap is KurumHesabi ? _benimkiler
            : _kurum.Checked ? _ilanlar.Where(i => i.KurumId == _kurumId).ToList() : _ilanlar;
        var sonuc = new IlanFiltre
        {
            Musait = _musait.Checked,
            Marka = Kutular.Secim(_marka), Model = Kutular.Secim(_model), Sehir = Kutular.Secim(_sehir),
            FiyatMax = Kutular.Deger(_fiyat),
            Siralama = Siralamalar[Math.Max(0, _siralama.SelectedIndex)].Deger
        }.Uygula(kaynak, Uygulama.Araclar);

        _kartlar.Goster(sonuc);
        _kartlar.Visible = sonuc.Count > 0;
        _bos.Visible = sonuc.Count == 0;
        _altBaslik.Text = Uygulama.Hesap is KurumHesabi { Onayli: false }
            ? "Kurum hesabın yönetici onayı bekliyor. Onaylanınca ilan verebilirsin."
            : sonuc.Count == 0 ? "Rent a car'ların günlük kiralık araçları" : $"{sonuc.Count} ilan · {sonuc.Count(i => i.Yayinda && !i.Kirada)} müsait · Rent a car'ların günlük kiralık araçları";
        _bos.Text = !_okundu ? "<br><br>İlanlar alınıyor…" : kaynak.Count == 0
            ? $"<br><br><size=16><b>Henüz ilan yok</b></size><br><br>{(Uygulama.Hesap is KurumHesabi ? "İlk ilanı sen ver." : "Rent a car'lar ilan verince burada görünecek.")}"
            : "<br><br><size=16><b>Bu filtrelere uyan ilan yok</b></size><br><br>Bir iki filtreyi kaldırmayı dene.";
        // Ortak veritabanına şu an ulaşılamıyorsa da gösterilmez, gerçek ilanlar birazdan gelebilir
        _ornek.Visible = _okundu && _ilanlar.Count == 0 && !_benim.Checked && GizliAyar.Oku(GizliAyar.OrtakBaglanti) is null && OrnekVeri.Yuklenebilir(Uygulama.Db);
        _bos.Dock = _ornek.Visible ? DockStyle.Top : DockStyle.Fill; // düğme yazının altında kalır
        _bos.Height = LogicalToDeviceUnits(140);
        _ornek.Top = _govde.Padding.Top + _bos.Height;
    }

    private void OrnekleriYukle()
    {
        string sifre;
        try
        {
            Cursor.Current = Cursors.WaitCursor;
            sifre = OrnekVeri.Yukle(Uygulama.Db, Uygulama.Araclar);
        }
        catch (KayitHatasi hata)
        {
            Kutucuk.Goster(FindForm(), hata.Message, "Örnek veri", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        finally { Cursor.Current = Cursors.Default; }
        Yenile();
        Kutucuk.Goster(FindForm(), "Örnek ilanlar yüklendi. Bu üç hesapla giriş yapıp deneyebilirsin:\n\n"
            + $"Müşteri: {OrnekVeri.Musteri}\nRent a car: {OrnekVeri.RentACar}\nİkinci rent a car: {OrnekVeri.IkinciRentACar}\nÜçünün şifresi: {sifre}\n\n"
            + "Şifre bir daha gösterilmez, not al. Unutursan yönetici yeni şifre verebilir.", "Örnek veri", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void IlanVer()
    {
        // İlanı yalnızca kurumlar verir: giriş yapılmamışsa kurum girişi açılır, başka hesapla girilmişse nedeni söylenir
        if (Uygulama.Hesap is null && !GirisForm.Ac(FindForm()!, HesapTuru.Kurum)) return;
        Uygulama.HesabiTazele();
        if (Uygulama.Hesap is not KurumHesabi kurum)
        {
            Kutucuk.Goster(FindForm(), "İlanı yalnızca kurum hesapları verebilir. Çıkış yapıp kurum hesabınla gir.", "İlan ver",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Yenile();
        if (!kurum.IlanVerebilir)
        {
            Kutucuk.Goster(FindForm(), "Kurum hesabın henüz onaylanmadı. Yönetici onaylayınca ilan verebilirsin.", "İlan ver",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new IlanForm(new Ilan(), kurum);
        if (form.ShowDialog(FindForm()) != DialogResult.OK) return;
        YeniIlaniGoster();
        Kutucuk.Goster(FindForm(), "İlanın yayında. Herkes İlanlar sayfasında görebilir.", "İlan ver", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>Yalnızca bu modelin ilanlarını listeler.</summary>
    public void ModeliGoster(Arac arac)
    {
        _benim.Checked = false;
        YeniIlaniGoster();
        _marka.SelectedItem = arac.Marka;
        _model.SelectedItem = arac.Model;
    }

    /// <summary>Haritada seçilen kurumun ilanlarını listeler.</summary>
    public void KurumuGoster(KiralamaYeri yer)
    {
        _benim.Checked = false;
        YeniIlaniGoster();
        _dolduruluyor = true;
        _kurumId = yer.KurumId ?? 0;
        _kurum.Text = _kurum.ToolTip = yer.Ad;
        _kurum.Checked = true;
        _dolduruluyor = false;
        Listele();
    }

    /// <summary>Açık kalan bir filtre yeni ilanı gizlemesin: filtreler kaldırılır, en yeni ilan başa gelir.</summary>
    private void YeniIlaniGoster()
    {
        _dolduruluyor = true;
        foreach (var kutu in new[] { _marka, _sehir, _siralama }) kutu.SelectedIndex = 0;
        _fiyat.EditValue = null;
        _kurum.Checked = _musait.Checked = false;
        _dolduruluyor = false;
        Yenile();
    }

    private void IlaniAc(Ilan ilan)
    {
        if (Uygulama.Araclar.Bul(ilan.AracId) is not { } arac) return;
        using var form = new IlanDetayForm(ilan, arac);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) Yenile();
    }

    private void TemaDegisti(object? gonderen, EventArgs e)
    {
        _bant.Appearance.BackColor = _filtreler.BackColor = Tema.Renk("Bant");
        _altBaslik.Appearance.ForeColor = Tema.Renk("Metin3");
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_filtreler is null || _filtreler.Controls.Count == 0) return; // sayfa henüz kuruluyor
        var kenar = Tema.KenarBoslugu(this);
        _baslik.Left = _altBaslik.Left = _filtreler.Left = kenar;
        _filtreler.Width = Width - 2 * kenar;
        // Kutular dar pencerede de tek satıra sığsın
        var aralik = LogicalToDeviceUnits(10);
        var genislik = Math.Min(LogicalToDeviceUnits(180), _filtreler.Width / _filtreler.Controls.Count - aralik);
        foreach (Control kutu in _filtreler.Controls) kutu.Width = genislik;
        _ver.Left = Width - kenar - _ver.Width;
        _ornek.Left = (_govde.Width - _ornek.Width) / 2;
        _govde.Padding = new Padding(kenar, LogicalToDeviceUnits(16), kenar - LogicalToDeviceUnits(24), 0);
    }
}
