using DevExpress.XtraEditors;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetim sayfasında Google ile girişin ayarlandığı bölüm.</summary>
public class GoogleAyari : AyarBolumu
{
    private const string KaydetYazisi = "Dene ve kaydet";

    private readonly TextEdit _id = new() { Dock = DockStyle.Top }, _gizli = new() { Dock = DockStyle.Top };
    private readonly SimpleButton _kaydet = new() { Dock = DockStyle.Left, Width = 170 };
    private readonly SimpleButton _sil = new() { Dock = DockStyle.Left, Width = 170, Text = "Google girişini kapat" };

    public GoogleAyari()
    {
        Tema.AnaDugme(_kaydet, KaydetYazisi);
        _id.Properties.NullValuePrompt = "..." + GoogleIstemci.IdSonu;
        _gizli.Properties.UseSystemPasswordChar = true;
        _kaydet.Click += async (_, _) => await Kaydet();
        _sil.Click += (_, _) => Sil();
        Diz(Etiket("Client ID"), _id, Etiket("Client secret"), _gizli,
            Aciklama("İkisi de Google Cloud'da Google Auth Platform → Clients bölümünde açılan Desktop app istemcisinden alınır. Yalnızca bu bilgisayarda, şifrelenmiş olarak saklanır."),
            Dugmeler(_kaydet, _sil));
    }

    public override void Yenile()
    {
        var kayitli = GizliAyar.GoogleOku() is not null;
        Durum.Text = kayitli ? "Google ile giriş açık. Kullanıcı girişinde \"Google ile devam et\" düğmesi çalışır."
            : "Google ile giriş ayarlanmamış. Bilgileri yapıştırınca kullanıcılar Google hesabıyla girebilir.";
        _sil.Visible = kayitli;
    }

    private async Task Kaydet()
    {
        Bildir("", false);
        var yeni = new GoogleIstemci(_id.Text.Trim(), _gizli.Text.Trim());
        _kaydet.Enabled = _sil.Enabled = false;
        _kaydet.Text = "Deneniyor...";
        try
        {
            await Uygulama.Google.Dene(yeni); // çalışmayan bilgi kaydedilmez
            if (IsDisposed) return;
            GizliAyar.GoogleYaz(yeni);
            _id.Text = _gizli.Text = "";
            Bildir("Bilgiler doğru ve kaydedildi.", false);
        }
        catch (KayitHatasi hata) { Bildir(hata.Message, true); }
        finally
        {
            _kaydet.Enabled = _sil.Enabled = true;
            _kaydet.Text = KaydetYazisi;
            Yenile();
        }
    }

    private void Sil()
    {
        var cevap = XtraMessageBox.Show(FindForm(), "Google girişi kapatılsın mı? Google ile girenler, bilgileri yeniden yapıştırana kadar hesaplarına giremez.",
            "Google girişi", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (cevap != DialogResult.Yes) return;
        GizliAyar.GoogleYaz(null);
        Bildir("Google girişi kapatıldı.", false);
        Yenile();
    }
}
