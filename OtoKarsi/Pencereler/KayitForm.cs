using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;

namespace OtoKarsi.Pencereler;

/// <summary>Yeni kullanıcı ya da kurum hesabı açar.</summary>
public class KayitForm : HesapFormu
{
    private readonly RadioGroup _tur = new() { Height = 34 };
    private readonly TextEdit _adSoyad = new(), _unvan = new(), _telefon = new(), _ad = new();
    private readonly ComboBoxEdit _sehir = new();
    private readonly TextEdit _sifre = SifreKutusu(), _tekrar = SifreKutusu();
    private readonly LabelControl _bilgi = new() { Text = " " };
    private readonly LayoutControlItem _kisiAlani;
    private readonly LayoutControlItem[] _kurumAlanlari;

    private bool Kurum => _tur.SelectedIndex == 1;

    public KayitForm() : base("Üye ol", "Üye ol")
    {
        _tur.Properties.Items.AddRange([new RadioGroupItem(0, "Kullanıcı"), new RadioGroupItem(1, "Kurum")]);
        _tur.Properties.BorderStyle = BorderStyles.NoBorder;
        _tur.SelectedIndex = 0;
        _sehir.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _sehir.Properties.DropDownRows = 12;
        _sehir.Properties.Items.AddRange(Iller.Hepsi.ToArray());
        _telefon.Properties.MaskSettings.Configure<DevExpress.XtraEditors.Mask.MaskSettings.Simple>(m => m.MaskExpression = "0000 000 00 00");

        Satir(_tur, 40);
        Satir(_bilgi, 26);
        _kisiAlani = Alan("Ad soyad", _adSoyad);
        _kurumAlanlari = [Alan("Kurum adı", _unvan), Alan("Telefon", _telefon), Alan("Şehir", _sehir)];
        Alan("Kullanıcı adı", _ad);
        Alan("Şifre", _sifre);
        Alan("Şifre (tekrar)", _tekrar);
        Bitir();

        _tur.SelectedIndexChanged += (_, _) => TuruUygula();
        TuruUygula();
    }

    private void TuruUygula()
    {
        Goster(!Kurum, _kisiAlani);
        Goster(Kurum, _kurumAlanlari);
        _bilgi.Text = Kurum ? "Yönetici onaylayınca ilan verebilirsin." : "Araçları kendi hesabınla ara ve karşılaştır.";
    }

    protected override Hesap? HesabiAl()
    {
        if (Kurum)
        {
            Dolu(_unvan, "Kurum adını yaz.");
            if (_telefon.Text.Count(char.IsDigit) != 11) Hata(_telefon, "Telefonu 11 hane olarak yaz.");
            Dolu(_sehir, "Şehir seç.");
        }
        else Dolu(_adSoyad, "Adını ve soyadını yaz.");
        Dolu(_ad, "Kullanıcı adını yaz.");
        YeniSifre(_sifre, _tekrar);
        if (HataVar) return null;

        Hesap hesap = Kurum
            ? new KurumHesabi { Unvan = _unvan.Text.Trim(), Telefon = _telefon.Text.Trim(), Sehir = _sehir.Text }
            : new KullaniciHesabi { AdSoyad = _adSoyad.Text.Trim() };
        hesap.GirisBilgisiVer(_ad.Text, _sifre.Text);
        Uygulama.Db.Hesaplar.Ekle(hesap);
        return hesap;
    }
}

/// <summary>İlk yönetici hesabını açar. Yalnızca hiç yönetici yokken kullanılır.</summary>
public class YoneticiKurForm : HesapFormu
{
    private readonly TextEdit _ad = new(), _sifre = SifreKutusu(), _tekrar = SifreKutusu();

    public YoneticiKurForm() : base("Yönetici hesabı oluştur", "Hesabı oluştur")
    {
        Satir(new LabelControl { Text = "Araçları ve kurumları yönetmek için bir yönetici hesabı gerekiyor.\r\nŞifreni unutma, programdan sıfırlanamaz." }, 48);
        Alan("Kullanıcı adı", _ad);
        Alan("Şifre", _sifre);
        Alan("Şifre (tekrar)", _tekrar);
        Bitir();
    }

    protected override Hesap? HesabiAl()
    {
        Dolu(_ad, "Kullanıcı adını yaz.");
        YeniSifre(_sifre, _tekrar);
        if (HataVar) return null;
        var hesap = new YoneticiHesabi();
        hesap.GirisBilgisiVer(_ad.Text, _sifre.Text);
        Uygulama.Db.Hesaplar.Ekle(hesap);
        return hesap;
    }
}
