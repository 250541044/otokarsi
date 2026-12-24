using DevExpress.XtraEditors;

namespace OtoKarsi.Pencereler;

/// <summary>Kullanıcı, kurum ve yönetici girişi.</summary>
public class GirisForm : HesapFormu
{
    private readonly TextEdit _ad = new(), _sifre = SifreKutusu();

    public GirisForm() : base("Giriş yap", "Giriş yap")
    {
        Alan("Kullanıcı adı", _ad);
        Alan("Şifre", _sifre);
        var uyeOl = new HyperlinkLabelControl { Text = "Hesabın yok mu? Üye ol" };
        uyeOl.Click += (_, _) => UyeOl();
        Bitir(uyeOl);
    }

    protected override Hesap? HesabiAl()
    {
        Dolu(_ad, "Kullanıcı adını yaz.");
        Dolu(_sifre, "Şifreni yaz.");
        if (HataVar) return null;
        if (Uygulama.Db.Hesaplar.GirisYap(_ad.Text, _sifre.Text) is { } hesap) return hesap;
        Hata(_sifre, "Kullanıcı adı veya şifre yanlış.");
        _sifre.SelectAll();
        _sifre.Focus();
        return null;
    }

    private void UyeOl()
    {
        using var kayit = new KayitForm();
        // Üye olan kişi giriş yapmış sayılır, bu pencereye gerek kalmaz
        if (kayit.ShowDialog(this) == DialogResult.OK) DialogResult = DialogResult.OK;
    }
}
