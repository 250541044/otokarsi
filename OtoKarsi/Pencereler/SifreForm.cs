using DevExpress.XtraEditors;

namespace OtoKarsi.Pencereler;

/// <summary>Giriş yapan kişi kendi şifresini değiştirir.</summary>
public class SifreDegistirForm : HesapFormu
{
    private readonly TextEdit _eski = SifreKutusu(), _sifre = SifreKutusu(), _tekrar = SifreKutusu();
    private readonly Hesap _hesap;

    public SifreDegistirForm(Hesap hesap) : base("Şifreni değiştir", "Şifreyi değiştir")
    {
        _hesap = hesap;
        Aciklama($"Hesap: {hesap.KullaniciAdi}");
        Alan("Şu anki şifre", _eski);
        Alan("Yeni şifre", _sifre);
        Alan("Yeni şifre (tekrar)", _tekrar);
        Bitir(hesap.Tur, 3, 126);
    }

    protected override Hesap? HesabiAl()
    {
        Dolu(_eski, "Şu anki şifreni yaz.");
        YeniSifre(_sifre, _tekrar);
        if (HataVar) return null;
        Uygulama.Db.Hesaplar.SifreDegistir(_hesap.Id, _eski.Text, _sifre.Text);
        return Uygulama.Db.Hesaplar.Getir(_hesap.Id);
    }
}

/// <summary>Yönetici, şifresini unutan kuruma ya da kullanıcıya yeni şifre verir.</summary>
public class SifreVerForm : HesapFormu
{
    private readonly TextEdit _sifre = SifreKutusu(), _tekrar = SifreKutusu();
    private readonly Hesap _hesap;

    public SifreVerForm(Hesap hesap) : base("Yeni şifre ver", "Yeni şifreyi kaydet")
    {
        _hesap = hesap;
        Aciklama($"{hesap.GorunenAd} · kullanıcı adı: {hesap.KullaniciAdi}");
        Alan("Yeni şifre", _sifre);
        Alan("Yeni şifre (tekrar)", _tekrar);
        Bitir(HesapTuru.Yonetici, 2, 126);
    }

    protected override Hesap? HesabiAl()
    {
        YeniSifre(_sifre, _tekrar);
        if (HataVar || Uygulama.Hesap is not { } yonetici) return null;
        Uygulama.Db.Hesaplar.SifreVer(_hesap.Id, _sifre.Text, yonetici);
        return _hesap;
    }

    // Yönetici kendi hesabında kalır, şifresini yenilediği hesaba geçmez
    protected override void Tamamla(Hesap hesap) => DialogResult = DialogResult.OK;
}
