using DevExpress.XtraEditors;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetim sayfasında ortak veritabanına bağlanılan bölüm.</summary>
public class VeritabaniAyari : AyarBolumu
{
    private const string BaglanYazisi = "Bağlan";

    private readonly TextEdit _adres = new() { Dock = DockStyle.Top }, _sifre = new() { Dock = DockStyle.Top };
    private readonly SimpleButton _baglan = new() { Dock = DockStyle.Left, Width = 170 };
    private readonly SimpleButton _yerel = new() { Dock = DockStyle.Left, Width = 250, Text = "Yalnızca bu bilgisayarı kullan" };

    public VeritabaniAyari()
    {
        Tema.AnaDugme(_baglan, BaglanYazisi);
        _sifre.Properties.UseSystemPasswordChar = true;
        _adres.Properties.NullValuePrompt = "postgresql://...";
        _baglan.Click += async (_, _) => await Baglan();
        _yerel.Click += (_, _) => YereleDon();

        Diz(Etiket("Bağlantı adresi"), _adres, Etiket("Veritabanı şifresi"), _sifre,
            Aciklama("Adres, Supabase'de Connect düğmesinin altındaki Session pooler bölümündedir. Adres ve şifre yalnızca bu bilgisayarda, şifrelenmiş olarak saklanır."),
            Dugmeler(_baglan, _yerel));
    }

    public override void Yenile()
    {
        var kayitli = GizliAyar.Oku(GizliAyar.OrtakBaglanti);
        Durum.Text = Uygulama.Db.Ortak ? "Ortak veritabanına bağlı. Hesapları ve ilanları bağlanan bütün bilgisayarlar görür."
            : kayitli is null ? "Kayıtlar yalnızca bu bilgisayarda. İlanları başka bilgisayarlarla paylaşmak için ortak veritabanına bağlan."
            : "Ortak veritabanına şu an ulaşılamıyor, bu bilgisayardaki kayıtlar kullanılıyor.";
        _yerel.Visible = kayitli is not null;
    }

    private async Task Baglan()
    {
        Bildir("", false);
        try
        {
            // Kutular boşsa kayıtlı bağlantı yeniden denenir
            var baglanti = _adres.Text.Trim() == "" && GizliAyar.Oku(GizliAyar.OrtakBaglanti) is { } kayitli
                ? kayitli : OrtakBaglanti.Olustur(_adres.Text, _sifre.Text);
            _baglan.Enabled = _yerel.Enabled = false;
            _baglan.Text = "Bağlanıyor...";
            var ortak = await Task.Run(() => new OrtakVeritabani(baglanti)); // ilk bağlantıda tablolar da kurulur
            if (IsDisposed) return;
            GizliAyar.Yaz(GizliAyar.OrtakBaglanti, baglanti);
            _adres.Text = _sifre.Text = "";
            var form = FindForm();
            Uygulama.VeritabaniniDegistir(ortak); // hesaplar değiştiği için çıkış yapılır ve bu sayfa kapanır
            XtraMessageBox.Show(form, "Ortak veritabanına bağlandın. Hesaplar artık orada tutuluyor, bu yüzden yeniden giriş yapman gerekir.",
                "Veritabanı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (KayitHatasi hata) { Bildir(hata.Message, true); }
        finally
        {
            _baglan.Enabled = _yerel.Enabled = true;
            _baglan.Text = BaglanYazisi;
            Yenile();
        }
    }

    private void YereleDon()
    {
        var cevap = XtraMessageBox.Show(FindForm(), "Bu bilgisayar ortak veritabanından ayrılsın mı? Ortak kayıtlar silinmez, istediğinde yeniden bağlanabilirsin.",
            "Veritabanı", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (cevap != DialogResult.Yes) return;
        GizliAyar.Yaz(GizliAyar.OrtakBaglanti, null);
        if (Uygulama.Db.Ortak) Uygulama.VeritabaniniDegistir(Uygulama.Yerel);
        Yenile();
    }
}
