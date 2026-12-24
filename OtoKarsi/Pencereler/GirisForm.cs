using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace OtoKarsi.Pencereler;

/// <summary>Kullanıcı, kurum ve yönetici girişi. Hangisi olduğu üstten seçilir.</summary>
public class GirisForm : HesapFormu
{
    private readonly TextEdit _ad = new(), _sifre = SifreKutusu();
    private readonly HyperlinkLabelControl _uyeOl = new();
    private readonly LayoutControlItem[] _alanlar;
    private LayoutControlItem? _uyeOlSatiri;
    private bool _ilkYonetici;

    public GirisForm(HesapTuru tur = HesapTuru.Kullanici) : base("Giriş yap", "Giriş yap", HesapTuru.Kullanici, HesapTuru.Kurum, HesapTuru.Yonetici)
    {
        _alanlar = [Alan("Kullanıcı adı", _ad), Alan("Şifre", _sifre)];
        _uyeOl.Appearance.LinkColor = _uyeOl.Appearance.VisitedColor = Tema.AltinYazi;
        _uyeOl.Click += (_, _) => UyeOl();
        Bitir(tur, 2);
    }

    protected override void AltSatirlar() => _uyeOlSatiri = Satir(_uyeOl);

    protected override void TurDegisti()
    {
        base.TurDegisti();
        HatalariTemizle();
        _ilkYonetici = Tur == HesapTuru.Yonetici && !Uygulama.Db.Hesaplar.YoneticiVarMi();
        Aciklama(_ilkYonetici ? "Henüz yönetici hesabı yok. İlk hesabı şimdi oluşturabilirsin."
            : Tur switch
            {
                HesapTuru.Kurum => "Galeri ve kiralama şirketleri buradan girer.",
                HesapTuru.Yonetici => "Bu bölüm yalnızca otokarşı yöneticileri içindir.",
                _ => "Araç arayanlar buradan girer."
            });
        DugmeYazisi = _ilkYonetici ? "Yönetici hesabı oluştur" : $"{Tur.Ad()} girişi yap";
        _uyeOl.Text = Tur == HesapTuru.Kurum ? "Kurumun kayıtlı değil mi? Kurum hesabı aç" : "Hesabın yok mu? Üye ol";
        Goster(!_ilkYonetici, _alanlar);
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
        Hata(_ad, $"Bu hesabın türü {hesap.Tur.Ad()}. Üstten {hesap.Tur.Ad()} seçeneğine geç.");
        return null;
    }

    private void UyeOl()
    {
        using var kayit = new KayitForm(Tur);
        // Üye olan kişi giriş yapmış sayılır, bu pencereye gerek kalmaz
        if (kayit.ShowDialog(this) == DialogResult.OK) DialogResult = DialogResult.OK;
    }
}
