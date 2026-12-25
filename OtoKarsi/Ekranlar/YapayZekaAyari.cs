using DevExpress.XtraEditors;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetim sayfasında Gemini anahtarının girildiği bölüm.</summary>
public class YapayZekaAyari : AyarBolumu
{
    private const string KaydetYazisi = "Dene ve kaydet";

    private readonly TextEdit _anahtar = new() { Dock = DockStyle.Top };
    private readonly SimpleButton _kaydet = new() { Dock = DockStyle.Left, Width = 170 };
    private readonly SimpleButton _sil = new() { Dock = DockStyle.Left, Width = 170, Text = "Anahtarı sil" };

    public YapayZekaAyari()
    {
        Tema.AnaDugme(_kaydet, KaydetYazisi);
        _anahtar.Properties.UseSystemPasswordChar = true;
        _kaydet.Click += async (_, _) => await Kaydet();
        _sil.Click += (_, _) => Sil();
        Diz(Etiket("Gemini API anahtarı"), _anahtar,
            Aciklama("Anahtar, Google AI Studio'da (aistudio.google.com) Get API key bölümünden ücretsiz alınır. Yalnızca bu bilgisayarda, şifrelenmiş olarak saklanır."),
            Dugmeler(_kaydet, _sil));
    }

    public override void Yenile()
    {
        var kayitli = GizliAyar.Oku(GizliAyar.GeminiAnahtari) is not null;
        Durum.Text = kayitli ? "Yapay zekâ hazır. Ana sayfadaki otokarşı AI bölümü araç önerebilir."
            : "Yapay zekâ anahtarı girilmemiş. Anahtarı yapıştırınca ana sayfadaki otokarşı AI bölümü çalışır.";
        _sil.Visible = kayitli;
    }

    private async Task Kaydet()
    {
        Bildir("", false);
        var anahtar = _anahtar.Text.Trim();
        _kaydet.Enabled = _sil.Enabled = false;
        _kaydet.Text = "Deneniyor...";
        try
        {
            await Uygulama.Onerici.AnahtariDene(anahtar); // çalışmayan anahtar kaydedilmez
            if (IsDisposed) return;
            GizliAyar.Yaz(GizliAyar.GeminiAnahtari, anahtar);
            _anahtar.Text = "";
            Bildir("Anahtar çalışıyor ve kaydedildi.", false);
        }
        catch (YapayZekaHatasi hata) { Bildir(hata.Message, true); }
        finally
        {
            _kaydet.Enabled = _sil.Enabled = true;
            _kaydet.Text = KaydetYazisi;
            Yenile();
        }
    }

    private void Sil()
    {
        var cevap = XtraMessageBox.Show(FindForm(), "Anahtar bu bilgisayardan silinsin mi? Yeniden yapıştırana kadar yapay zekâ öneri yapamaz.",
            "Yapay zekâ", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (cevap != DialogResult.Yes) return;
        GizliAyar.Yaz(GizliAyar.GeminiAnahtari, null);
        Bildir("Anahtar silindi.", false);
        Yenile();
    }
}
