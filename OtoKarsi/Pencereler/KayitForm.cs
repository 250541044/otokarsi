using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoKarsi.Pencereler;

/// <summary>Yeni kullanıcı ya da kurum hesabı açar.</summary>
public class KayitForm : HesapFormu
{
    private readonly TextEdit _adSoyad = new(), _unvan = new(), _telefon = new(), _ad = new();
    private readonly ComboBoxEdit _kurumTuru = new(), _sehir = new();
    private readonly TextEdit _sifre = SifreKutusu(), _tekrar = SifreKutusu();
    private readonly bool _kurum;

    public KayitForm(HesapTuru tur = HesapTuru.Kullanici)
        : base(tur == HesapTuru.Kurum ? "Kurum hesabı aç" : "Üye ol", tur == HesapTuru.Kurum ? "Kurum hesabı aç" : "Üye ol")
    {
        _kurum = tur == HesapTuru.Kurum;
        Aciklama(_kurum ? "Yönetici onaylayınca ilan verebilirsin." : "Araçları kendi hesabınla ara ve karşılaştır.");
        _kurumTuru.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _kurumTuru.Properties.Items.AddRange(["Galeri (satar ve kiralar)", "Rent a car (yalnızca kiralar)"]); // KurumTuru sırasıyla
        _kurumTuru.Properties.NullValuePrompt = "Galeri ya da rent a car";
        _sehir.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _sehir.Properties.DropDownRows = 12;
        _sehir.Properties.Items.AddRange(Iller.Hepsi.ToArray());
        _telefon.Properties.MaskSettings.Configure<DevExpress.XtraEditors.Mask.MaskSettings.Simple>(m => m.MaskExpression = "0000 000 00 00");

        if (_kurum)
        {
            Alan("Kurum türü", _kurumTuru);
            Alan("Kurum adı", _unvan);
            var telefon = Alan("Telefon", _telefon);
            Alan("Şehir", _sehir).Move(telefon, DevExpress.XtraLayout.Utils.InsertType.Right);
        }
        else Alan("Ad soyad", _adSoyad);
        Alan("Kullanıcı adı", _ad);
        Alan("Şifre", _sifre);
        Alan("Şifre (tekrar)", _tekrar);
        Bitir(tur, _kurum ? 6 : 4, 126);
    }

    protected override Hesap? HesabiAl()
    {
        if (_kurum)
        {
            Dolu(_kurumTuru, "Kurum türünü seç.");
            Dolu(_unvan, "Kurum adını yaz.");
            if (_telefon.Text.Count(char.IsDigit) != 11) Hata(_telefon, "Telefonu 11 hane olarak yaz.");
            Dolu(_sehir, "Şehir seç.");
        }
        else Dolu(_adSoyad, "Adını ve soyadını yaz.");
        Dolu(_ad, "Kullanıcı adını yaz.");
        YeniSifre(_sifre, _tekrar);
        if (HataVar) return null;

        Hesap hesap = _kurum
            ? new KurumHesabi { KurumTuru = (KurumTuru)_kurumTuru.SelectedIndex, Unvan = _unvan.Text.Trim(), Telefon = _telefon.Text.Trim(), Sehir = Kutular.Metin(_sehir) }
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
        Aciklama("Araçları ve kurumları bu hesapla yöneteceksin. Şifreni unutma, programdan sıfırlanamaz.");
        Alan("Kullanıcı adı", _ad);
        Alan("Şifre", _sifre);
        Alan("Şifre (tekrar)", _tekrar);
        Bitir(HesapTuru.Yonetici, 3, 126);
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
