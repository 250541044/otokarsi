using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace OtoKarsi.Pencereler;

/// <summary>Kullanıcı girişi tek başına, kurum ve yönetici girişi ayrı bir pencerede açılır.</summary>
public class GirisForm : HesapFormu
{
    private readonly TextEdit _ad = new(), _sifre = SifreKutusu();
    private readonly HyperlinkLabelControl _uyeOl = Baglanti(), _digerGiris = Baglanti(), _unuttum = Baglanti();
    private readonly SimpleButton _google = new() { Text = GoogleYazisi };
    private readonly CancellationTokenSource _googleIptal = new();
    private readonly LayoutControlItem[] _alanlar;
    private readonly bool _kullaniciGirisi;
    private LayoutControlItem? _uyeOlSatiri, _unuttumSatiri;
    private bool _ilkYonetici;
    private const string GoogleYazisi = "Google ile devam et";

    public GirisForm(HesapTuru tur = HesapTuru.Kullanici)
        : base(tur == HesapTuru.Kullanici ? "Giriş yap" : "Kurumsal giriş", "Giriş yap", tur == HesapTuru.Kullanici ? [] : [HesapTuru.Kurum, HesapTuru.Yonetici])
    {
        _kullaniciGirisi = tur == HesapTuru.Kullanici;
        _alanlar = [Alan("Kullanıcı adı", _ad), Alan("Şifre", _sifre)];
        _uyeOl.Text = _kullaniciGirisi ? "Hesabın yok mu? Üye ol" : "Kurumun kayıtlı değil mi? Kurum hesabı aç";
        _digerGiris.Text = _kullaniciGirisi ? "Kurum veya yönetici misin? Kurumsal girişe geç" : "Kullanıcı girişine dön";
        _unuttum.Text = "Şifremi unuttum";
        _unuttum.Click += (_, _) => Kutucuk.Goster(this, UnuttumYazisi, "Şifremi unuttum", MessageBoxButtons.OK, MessageBoxIcon.Information);
        _uyeOl.Click += (_, _) => UyeOl();
        _digerGiris.Click += (_, _) => DigerGiriseGec();
        _google.Click += async (_, _) => await GoogleIleGir();
        Bitir(tur, _kullaniciGirisi ? 3 : 2, _kullaniciGirisi ? 126 : 184);
    }

    /// <summary>Giriş penceresini açar; kullanıcı ve kurumsal giriş arasında geçilirse ötekini gösterir. Giriş yapılırsa true döner.</summary>
    public static bool Ac(IWin32Window sahip, HesapTuru tur = HesapTuru.Kullanici)
    {
        Program.BaglantiyiTamamla();
        while (true)
        {
            using var form = new GirisForm(tur);
            var sonuc = form.ShowDialog(sahip);
            if (sonuc != DialogResult.Retry) return sonuc == DialogResult.OK;
            tur = form._kullaniciGirisi ? HesapTuru.Kurum : HesapTuru.Kullanici;
        }
    }

    protected override void AltSatirlar()
    {
        if (_kullaniciGirisi)
        {
            var google = Satir(_google);
            google.SizeConstraintsType = SizeConstraintsType.Custom;
            google.MinSize = new Size(60, 48);
            google.MaxSize = new Size(0, 48);
        }
        _unuttumSatiri = Satir(_unuttum);
        _uyeOlSatiri = Satir(_uyeOl);
        Satir(_digerGiris);
    }

    /// <summary>Kişi tarayıcısında Google'a girer. Pencere kapanırsa bekleme biter.</summary>
    private async Task GoogleIleGir()
    {
        HatalariTemizle();
        _google.Enabled = false;
        _google.Text = "Tarayıcıda Google hesabını seç...";
        try
        {
            var kisi = await Uygulama.Google.GirisYap(_googleIptal.Token);
            if (IsDisposed) return;
            Activate();
            Tamamla(Uygulama.Db.Hesaplar.GoogleIleGir(kisi.Kimlik, kisi.Ad));
        }
        catch (OperationCanceledException) { }
        catch (KayitHatasi hata) { if (!IsDisposed) Bilgi(hata.Message); }
        finally
        {
            if (!IsDisposed)
            {
                _google.Enabled = true;
                _google.Text = GoogleYazisi;
            }
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _googleIptal.Cancel();
        base.OnFormClosed(e);
    }

    protected override void TurDegisti()
    {
        base.TurDegisti();
        HatalariTemizle();
        _ilkYonetici = Tur == HesapTuru.Yonetici && !Uygulama.Db.Hesaplar.YoneticiVarMi();
        Aciklama(_ilkYonetici ? "Henüz yönetici hesabı yok. İlk hesabı şimdi oluşturabilirsin."
            : Tur switch
            {
                HesapTuru.Kurum => "Rent a car şirketleri buradan girer.",
                HesapTuru.Yonetici => "Bu bölüm yalnızca otokarşı yöneticileri içindir.",
                _ => "Hesabınla devam et."
            });
        DugmeYazisi = _ilkYonetici ? "Yönetici hesabı oluştur" : Tur == HesapTuru.Kullanici ? "Giriş yap" : $"{Tur.Ad()} girişi yap";
        Goster(!_ilkYonetici, _alanlar);
        if (_unuttumSatiri is not null) Goster(!_ilkYonetici, _unuttumSatiri);
        if (_uyeOlSatiri is not null) Goster(Tur != HesapTuru.Yonetici, _uyeOlSatiri);
    }

    protected override Hesap? HesabiAl()
    {
        if (_ilkYonetici)
        {
            using var kur = new YoneticiKurForm();
            return kur.ShowDialog(this) == DialogResult.OK ? Uygulama.Hesap : null;
        }
        Dolu(_ad, "Kullanıcı adını yaz.");
        Dolu(_sifre, "Şifreni yaz.");
        if (HataVar) return null;
        if (Uygulama.Db.Hesaplar.GirisYap(_ad.Text, _sifre.Text) is not { } hesap)
        {
            Hata(_sifre, "Kullanıcı adı veya şifre yanlış.");
            _sifre.SelectAll();
            _sifre.Focus();
            return null;
        }
        if (hesap.Tur == Tur) return hesap;
        Hata(_ad, _kullaniciGirisi ? "Bu hesap kurumsal girişten açılır. Alttaki bağlantıya bas."
            : hesap.Tur == HesapTuru.Kullanici ? "Bu bir kullanıcı hesabı. Alttan kullanıcı girişine dön."
            : $"Bu hesabın türü {hesap.Tur.Ad()}. Üstten {hesap.Tur.Ad()} seçeneğine geç.");
        return null;
    }

    private string UnuttumYazisi => Tur == HesapTuru.Yonetici
        ? "Yönetici şifresi programdan sıfırlanamaz. Veritabanının sahibi eski yönetici hesabını silerse Yönetim sayfası yeni hesap açtırır. Adımlar README dosyasında yazıyor."
        : "Yöneticiye kullanıcı adını söyle. Sana Yönetim sayfasından yeni şifre verir, girince onu değiştirebilirsin.";

    private void DigerGiriseGec() => DialogResult = DialogResult.Retry;

    private void UyeOl()
    {
        using var kayit = new KayitForm(Tur);
        // Üye olan kişi giriş yapmış sayılır, bu pencereye gerek kalmaz
        if (kayit.ShowDialog(this) == DialogResult.OK) DialogResult = DialogResult.OK;
    }

    private static HyperlinkLabelControl Baglanti()
    {
        var baglanti = new HyperlinkLabelControl();
        baglanti.Appearance.LinkColor = baglanti.Appearance.VisitedColor = Tema.AltinYazi;
        return baglanti;
    }
}
