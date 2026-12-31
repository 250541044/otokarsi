using System.Windows.Forms.Integration;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Ekranlar;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Pencereler;

/// <summary>Üstte sitedeki gibi menü, altında seçilen sayfa.</summary>
public class AnaForm : OtoForm
{
    private readonly UstMenu _menu = new();
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private readonly Dictionary<Sayfa, Control> _ekranlar = [];
    private readonly AnaSayfa _ana = new();
    private readonly MarkaSayfasi _marka = new();
    private Sayfa _acik = Sayfa.Ana;
    // Başka bilgisayardan gelen talep ve mesajlar yarım dakikada bir sayılır
    private readonly System.Windows.Forms.Timer _bildirimSaati = new() { Interval = 30_000 };

    public AnaForm(Sayfa sayfa = Sayfa.Ana)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "otokarşı";
        IconOptions.Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        ClientSize = new Size(1360, 800);
        MinimumSize = new Size(1100, 640);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        Controls.Add(_icerik);
        Controls.Add(new ElementHost { Dock = DockStyle.Top, Height = 76, Child = _menu });
        ResumeLayout(false);

        _menu.SayfaSecildi += SayfayiAc;
        _menu.TemaSecildi += TemaSec;
        _menu.DilSecildi += DilSec;
        _menu.GirisTiklandi += GirisCikis;
        _menu.SifreTiklandi += SifreDegistir;
        _menu.BaglantiIstendi += YenidenBaglan;
        _menu.MesajlarIstendi += MesajlariAc;
        _menu.Baglaniyor = () => Program.Baglaniyor;
        _menu.OrtakBekleniyor = () => GizliAyar.Oku(GizliAyar.OrtakBaglanti) is not null;
        _ana.AramaIstendi += AramayiAc;
        _ana.MarkaIstendi += MarkayiAc;
        _ana.KarsilastirIstendi += KarsilastirmayaEkle;
        _ana.IlanIstendi += IlaniAc;
        _marka.AnaSayfaIstendi += AnaSayfayiAc;
        _marka.MarkalarIstendi += MarkalariAc;
        _marka.KarsilastirIstendi += KarsilastirmayaEkle;
        Uygulama.AraclarDegisti += AraclarDegisti;
        Uygulama.KarsilastirmaDegisti += KarsilastirmaDegisti;
        Uygulama.HesapDegisti += HesapDegisti;
        Uygulama.VeritabaniDegisti += VeritabaniDegisti;
        _bildirimSaati.Tick += (_, _) => BildirimleriSay();
        _bildirimSaati.Start();
        SayfayiAc(sayfa);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await Program.BaglantiyiBekle();
        if (IsDisposed) return;
        _menu.Yenile(_acik); // "Bağlanıyor…" yazısı kalkar
        _hazirlamaSaati.Tick += (_, _) => SiradakiSayfayiHazirla();
        _hazirlamaSaati.Start();
    }

    // Katalog, ilanlar ve karşılaştırma ilk açılışta yavaş kurulur; kullanıcı bir şeye dokunmazken önceden hazırlanır
    private readonly System.Windows.Forms.Timer _hazirlamaSaati = new() { Interval = 700 };

    private void SiradakiSayfayiHazirla()
    {
        if (ActiveForm != this && ActiveForm is not null) return; // üstte başka pencere açık
        if (BostaGecenSure() < 1200) return;
        if (!_ekranlar.ContainsKey(Sayfa.Arama)) Ekle(Sayfa.Arama, AramaKur());
        else if (!_ekranlar.ContainsKey(Sayfa.Ilanlar)) Ekle(Sayfa.Ilanlar, new IlanlarEkrani());
        else if (!_ekranlar.ContainsKey(Sayfa.Karsilastirma)) Ekle(Sayfa.Karsilastirma, new KarsilastirmaEkrani());
        else _hazirlamaSaati.Stop();
    }

    private AramaEkrani AramaKur() => new(MarkayiAc, KarsilastirmayaEkle, ModelIlanlariniAc);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct SonGiris { public uint Boyut, An; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref SonGiris bilgi);

    /// <summary>Fareye ya da klavyeye son dokunuştan beri geçen süre, milisaniye.</summary>
    private static uint BostaGecenSure()
    {
        var bilgi = new SonGiris { Boyut = 8 };
        return GetLastInputInfo(ref bilgi) ? (uint)Environment.TickCount - bilgi.An : 0;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _bildirimSaati.Dispose();
            _hazirlamaSaati.Dispose();
            Uygulama.AraclarDegisti -= AraclarDegisti;
            Uygulama.KarsilastirmaDegisti -= KarsilastirmaDegisti;
            Uygulama.HesapDegisti -= HesapDegisti;
            Uygulama.VeritabaniDegisti -= VeritabaniDegisti;
        }
        base.Dispose(disposing);
    }

    // ---------- Sayfalar ----------

    public void AnaSayfayiAc()
    {
        Goster(Sayfa.Ana, () => new ElementHost { Child = _ana });
        _ana.BasaDon();
    }

    public void MarkalariAc()
    {
        Goster(Sayfa.Ana, () => new ElementHost { Child = _ana });
        _ana.MarkalaraGit();
        _menu.Yenile(Sayfa.Markalar);
    }

    public void MarkayiAc(string marka)
    {
        _marka.Goster(marka);
        Goster(Sayfa.Markalar, () => new ElementHost { Child = _marka });
    }

    /// <summary>Metin verilirse önceki filtreler temizlenir ve o metin aranır.</summary>
    public void AramayiAc(string? metin = null)
    {
        var ekran = (AramaEkrani)Goster(Sayfa.Arama, AramaKur);
        ekran.IlanSayilariniYenile();
        if (metin is not null) ekran.MetinAra(metin);
    }

    public void IlanlariAc() => ((IlanlarEkrani)Goster(Sayfa.Ilanlar, () => new IlanlarEkrani())).Yenile();

    /// <summary>Araç verilirse yalnızca o modelin ilanları listelenir.</summary>
    private void ModelIlanlariniAc(Arac? arac)
    {
        IlanlariAc();
        if (arac is not null) ((IlanlarEkrani)_ekranlar[Sayfa.Ilanlar]).ModeliGoster(arac);
    }

    public void KarsilastirmayiAc() => ((KarsilastirmaEkrani)Goster(Sayfa.Karsilastirma, () => new KarsilastirmaEkrani())).Yenile();

    public void TurkiyeyiAc() => Goster(Sayfa.Turkiye, () => new ElementHost { Child = new TurkiyeSayfasi() });

    public async void RentACariAc()
    {
        var ekran = (RentACarEkrani)Goster(Sayfa.RentACar, () =>
        {
            var yeni = new RentACarEkrani();
            yeni.IlanlarIstendi += y =>
            {
                IlanlariAc();
                ((IlanlarEkrani)_ekranlar[Sayfa.Ilanlar]).KurumuGoster(y);
            };
            return yeni;
        });
        await ekran.Yenile();
    }

    /// <summary>Müşteri Hesabım sayfasını, kurum kendi panelini görür.</summary>
    public void PaneliAc()
    {
        // Hesap değiştiyse öbür hesabın sayfası atılır
        if (_ekranlar.TryGetValue(Sayfa.Panel, out var eski) && !Equals(eski.Tag, Uygulama.Hesap?.Id))
        {
            _ekranlar.Remove(Sayfa.Panel);
            eski.Dispose();
        }
        if (Uygulama.Hesap is not (KullaniciHesabi or KurumHesabi))
        {
            if (!GirisForm.Ac(this) || Uygulama.Hesap is YoneticiHesabi) { _menu.Yenile(_acik); return; }
        }
        Uygulama.HesabiTazele();
        ((PanelEkrani)Goster(Sayfa.Panel, () =>
        {
            PanelEkrani panel;
            if (Uygulama.Hesap is KurumHesabi)
            {
                var kurum = new KurumPaneli();
                kurum.HaritaIstendi += RentACariAc;
                panel = kurum;
            }
            else panel = new HesabimEkrani();
            panel.Tag = Uygulama.Hesap?.Id;
            panel.BildirimDegisti += BildirimleriSay;
            return panel;
        })).Yenile();
    }

    /// <summary>Menüdeki sohbet simgesi: panelin Mesajlar bölümünü açar.</summary>
    public void MesajlariAc()
    {
        PaneliAc();
        if (_acik == Sayfa.Panel) ((PanelEkrani)_ekranlar[Sayfa.Panel]).MesajlariAc();
    }

    private async void BildirimleriSay()
    {
        if (Uygulama.Hesap is not { } hesap)
        {
            _menu.Bildirim = _menu.OkunmamisMesaj = 0;
            return;
        }
        var db = Uygulama.Db;
        try
        {
            var (sayi, mesaj) = await Task.Run(() => (db.Talepler.BildirimSayisi(hesap), db.Mesajlar.OkunmamisSayisi(hesap)));
            if (!IsDisposed && Uygulama.Hesap?.Id == hesap.Id) (_menu.Bildirim, _menu.OkunmamisMesaj) = (sayi, mesaj);
        }
        catch (Exception hata) when (hata is KayitHatasi or System.Data.Common.DbException) { } // bağlantı koptuysa eski sayı kalır
    }

    /// <summary>Yönetim ekranını yalnızca yönetici açabilir. Hiç yönetici yoksa ilk hesap burada açılır.</summary>
    public void YonetimiAc()
    {
        Program.BaglantiyiTamamla();
        if (Uygulama.Hesap is null)
        {
            if (Uygulama.Db.Hesaplar.YoneticiVarMi()) GirisForm.Ac(this, HesapTuru.Yonetici);
            else
            {
                using var kur = new YoneticiKurForm();
                kur.ShowDialog(this);
            }
        }
        if (Uygulama.Hesap is { AraclariYonetebilir: true })
        {
            ((YonetimEkrani)Goster(Sayfa.Yonetim, () => new YonetimEkrani())).Yenile();
            return;
        }
        _menu.Yenile(_acik);
        if (Uygulama.Hesap is not null)
            Kutucuk.Goster(this, "Bu sayfayı yalnızca yöneticiler açabilir.", "Yönetim", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void SayfayiAc(Sayfa sayfa)
    {
        switch (sayfa)
        {
            case Sayfa.Ana: AnaSayfayiAc(); break;
            case Sayfa.Arama: AramayiAc(); break;
            case Sayfa.Ilanlar: IlanlariAc(); break;
            case Sayfa.Markalar: MarkalariAc(); break;
            case Sayfa.Karsilastirma: KarsilastirmayiAc(); break;
            case Sayfa.Turkiye: TurkiyeyiAc(); break;
            case Sayfa.RentACar: RentACariAc(); break;
            case Sayfa.Yonetim: YonetimiAc(); break;
            case Sayfa.Panel: PaneliAc(); break;
        }
    }

    private Control Goster(Sayfa sayfa, Func<Control> olustur)
    {
        if (!_ekranlar.TryGetValue(sayfa, out var ekran)) ekran = Ekle(sayfa, olustur());
        // Önce yeni sayfa görünür, sonra eskisi gizlenir; arada boş zemin görünmez
        ekran.Visible = true;
        ekran.BringToFront();
        foreach (var diger in _ekranlar.Values) if (diger != ekran) diger.Visible = false;
        _acik = sayfa;
        _menu.Yenile(sayfa);
        return ekran;
    }

    private Control Ekle(Sayfa sayfa, Control ekran)
    {
        _ekranlar[sayfa] = ekran;
        ekran.Dock = DockStyle.Fill;
        ekran.Visible = false;
        _icerik.Controls.Add(ekran);
        return ekran;
    }

    // ---------- Ortak işler ----------

    public void KarsilastirmayaEkle(int aracId)
    {
        if (!Uygulama.KarsilastirmaDegistir(aracId))
            Kutucuk.Goster(this, $"En fazla {Uygulama.EnFazlaKarsilastirma} araç karşılaştırabilirsin. Önce birini çıkar.",
                "Karşılaştırma dolu", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void IlaniAc(Ilan ilan)
    {
        if (Uygulama.Araclar.Bul(ilan.AracId) is not { } arac) return;
        using var form = new IlanDetayForm(ilan, arac);
        if (form.ShowDialog(this) == DialogResult.OK) _ana.OneriyiTemizle(); // ilan değişti ya da silindi
    }

    private void TemaSec(bool gece)
    {
        if (gece == Tema.Gece) return;
        Tema.Degistir();
        _ana.TemaDegisti();
        _menu.Yenile(_acik);
    }

    /// <summary>Tıklama bittikten sonra çalışır, çünkü bu pencere kapanıp yenisi açılır.</summary>
    private void DilSec(bool ingilizce)
    {
        if (ingilizce != Dil.Ingilizce) BeginInvoke(() => Program.DiliDegistir(this, ingilizce, _acik));
    }

    /// <summary>Menüdeki "Çevrimdışı" yazısına basılınca ortak veritabanını yeniden dener.</summary>
    private async void YenidenBaglan()
    {
        if (Program.Baglaniyor || GizliAyar.Oku(GizliAyar.OrtakBaglanti) is not { } baglanti) return;
        try
        {
            var (db, araclar) = await Task.Run(() =>
            {
                var yeni = new OrtakVeritabani(baglanti);
                return (yeni, new AracDeposu(yeni.Araclar.Hepsi()));
            });
            Uygulama.VeritabaniniDegistir(db, araclar);
        }
        catch (BaglantiHatasi hata) { Kutucuk.Goster(this, hata.Message, "Ortak veritabanı", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }

    private void GirisCikis()
    {
        if (Uygulama.Hesap is not null)
        {
            Uygulama.HesapAyarla(null);
            return;
        }
        if (!GirisForm.Ac(this)) return;
        // Kurum ve yönetici doğrudan kendi işinin olduğu sayfaya gider
        if (Uygulama.Hesap is KurumHesabi) PaneliAc();
        else if (Uygulama.Hesap is YoneticiHesabi) YonetimiAc();
    }

    private void SifreDegistir()
    {
        if (Uygulama.Hesap is not { } hesap) return;
        if (hesap is KullaniciHesabi { GoogleKimlik: not null })
        {
            Kutucuk.Goster(this, "Bu hesaba Google ile giriyorsun, ayrı bir şifresi yok.", "Şifre", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new SifreDegistirForm(hesap);
        if (form.ShowDialog(this) == DialogResult.OK)
            Kutucuk.Goster(this, "Şifren değişti. Bundan sonra yeni şifrenle gir.", "Şifre", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void HesapDegisti()
    {
        BildirimleriSay();
        // Çıkış yapılınca kişisel sayfalar açık kalmasın
        if (Uygulama.Hesap is null && _acik is (Sayfa.Yonetim or Sayfa.Panel)) AnaSayfayiAc();
        else _menu.Yenile(_acik);
    }

    private void VeritabaniDegisti()
    {
        Resimler.IlanlariUnut();
        _ana.OneriyiTemizle();
        _menu.Yenile(_acik);
        if (_acik is Sayfa.Ilanlar or Sayfa.Arama or Sayfa.RentACar) SayfayiAc(_acik); // açık sayfa yeni kayıtları göstersin
    }

    private void KarsilastirmaDegisti()
    {
        _menu.Yenile(_acik);
        _ana.KarsilastirmayiYenile();
        _marka.KarsilastirmayiYenile();
    }

    private void AraclarDegisti()
    {
        _ana.AraclariYenile();
        if (_marka.MarkaAdi != "") _marka.Goster(_marka.MarkaAdi);
    }
}
