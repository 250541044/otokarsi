using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetim sayfasında ortak veritabanına bağlanılan bölüm.</summary>
public class VeritabaniAyari : PanelControl
{
    private const string BaglanYazisi = "Bağlan";

    private readonly LabelControl _durum = Yazi(58), _mesaj = Yazi(48);
    private readonly TextEdit _adres = new() { Dock = DockStyle.Top }, _sifre = new() { Dock = DockStyle.Top };
    private readonly SimpleButton _baglan = new() { Dock = DockStyle.Left, Width = 170 };
    private readonly SimpleButton _yerel = new() { Dock = DockStyle.Left, Width = 250, Text = "Yalnızca bu bilgisayarı kullan" };

    public VeritabaniAyari()
    {
        BorderStyle = BorderStyles.NoBorder;
        Tema.AnaDugme(_baglan, BaglanYazisi);
        _sifre.Properties.UseSystemPasswordChar = true;
        _adres.Properties.NullValuePrompt = "postgresql://...";
        _baglan.Click += async (_, _) => await Baglan();
        _yerel.Click += (_, _) => YereleDon();

        var dugmeler = new PanelControl { Dock = DockStyle.Top, Height = 44, BorderStyle = BorderStyles.NoBorder };
        dugmeler.Controls.AddRange([_yerel, new PanelControl { Dock = DockStyle.Left, Width = 10, BorderStyle = BorderStyles.NoBorder }, _baglan]);
        var aciklama = Yazi(60);
        aciklama.Text = "Adres, Supabase'de Connect düğmesinin altındaki Session pooler bölümündedir. Adres ve şifre yalnızca bu bilgisayarda, şifrelenmiş olarak saklanır.";
        var kutu = new PanelControl { Dock = DockStyle.Left, Width = 684, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(24, 14, 0, 0) };
        // Üste yaslanan denetimlerde son eklenen en üstte durur
        kutu.Controls.AddRange([_mesaj, dugmeler, aciklama, _sifre, Etiket("Veritabanı şifresi"), _adres, Etiket("Bağlantı adresi"), _durum]);
        Controls.Add(kutu);
        Yenile();
    }

    public void Yenile()
    {
        var kayitli = GizliAyar.Oku(GizliAyar.OrtakBaglanti);
        _durum.Text = Uygulama.Db.Ortak ? "Ortak veritabanına bağlı. Hesapları ve ilanları bağlanan bütün bilgisayarlar görür."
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

    private void Bildir(string mesaj, bool hata)
    {
        _mesaj.Text = mesaj;
        _mesaj.Appearance.ForeColor = hata ? DevExpress.LookAndFeel.DXSkinColors.ForeColors.Critical : Color.Empty;
    }

    private static LabelControl Etiket(string yazi)
    {
        var etiket = Yazi(32);
        etiket.Text = yazi;
        etiket.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
        return etiket;
    }

    private static LabelControl Yazi(int yukseklik)
    {
        var yazi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = yukseklik };
        yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        return yazi;
    }
}
