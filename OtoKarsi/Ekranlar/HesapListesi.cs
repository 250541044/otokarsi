using DevExpress.XtraEditors;
using OtoKarsi.Pencereler;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetimdeki hesap tablolarının ortak yanı: seçili hesaba yeni şifre verme.</summary>
public abstract class HesapListesi<T> : KayitListesi<T> where T : Hesap
{
    private readonly SimpleButton _sifre;

    protected HesapListesi(string bosYazisi) : base(bosYazisi) => _sifre = Dugme("Yeni şifre ver", 150, SifreVer);

    protected override int Kimlik(T hesap) => hesap.Id;

    protected override void DugmeleriYenile() => _sifre.Enabled = Secili is not null;

    private void SifreVer()
    {
        if (Secili is not { } hesap) return;
        using var form = new SifreVerForm(hesap);
        if (form.ShowDialog(FindForm()) != DialogResult.OK) return;
        XtraMessageBox.Show(FindForm(), $"{hesap.GorunenAd} artık yeni şifreyle girebilir. Şifreyi kendisine ilet, girince değiştirebilir.",
            "Yeni şifre", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
