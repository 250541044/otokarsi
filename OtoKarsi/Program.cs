using System.Globalization;
using System.Windows.Threading;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Pencereler;

namespace OtoKarsi;

public static class Program
{
    private static readonly ApplicationContext Baglam = new();

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => HataGoster(e.Exception);
        Dispatcher.CurrentDispatcher.UnhandledException += (_, e) => // WPF sayfalarından gelenler
        {
            HataGoster(e.Exception);
            e.Handled = true;
        };
        Hazirla(Path.Combine(AppContext.BaseDirectory, "otokarsi-veri.db"));
        OrtagaBaglan();
        Baglam.MainForm = new AnaForm();
        Application.Run(Baglam);
    }

    /// <summary>Dili değiştirir: pencere aynı yerde, aynı sayfayla yeni dilde yeniden açılır. Giriş ve karşılaştırma korunur.</summary>
    public static void DiliDegistir(AnaForm eski, bool ingilizce, Vitrin.Sayfa sayfa)
    {
        Dil.Ingilizce = ingilizce;
        Uygulama.Yerel.Ayarlar.Yaz("dil", ingilizce ? "en" : "tr");
        var yeni = new AnaForm(sayfa) { StartPosition = FormStartPosition.Manual, Bounds = eski.WindowState == FormWindowState.Normal ? eski.Bounds : eski.RestoreBounds, WindowState = eski.WindowState };
        Baglam.MainForm = yeni;
        yeni.Show();
        eski.Dispose();
    }

    /// <summary>Dil, yazı tipi, veritabanı ve temayı kurar.</summary>
    public static void Hazirla(string veritabaniYolu)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = tr;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = tr;

        Localizer.Active = new TurkceMetinler();
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 10F);
        WindowsFormsSettings.AllowRoundedWindowCorners = DevExpress.Utils.DefaultBoolean.True;

        Uygulama.Baslat(veritabaniYolu);
        Dil.Ingilizce = Uygulama.Yerel.Ayarlar.Oku("dil") == "en";
        Vitrin.VitrinDil.Kur();
        Tema.Uygula(Uygulama.Yerel.Ayarlar.Oku("tema") != "gunduz");
        Uygulama.Onerici = new GeminiOnerici(() => GizliAyar.Oku(GizliAyar.GeminiAnahtari));
        Uygulama.Google = new GoogleGirisi(GizliAyar.GoogleOku, adres => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(adres) { UseShellExecute = true }));
    }

    // ---------- Ortak veritabanı ----------

    private static Task<(Veritabani Db, AracDeposu Araclar)?>? _baglanma;

    /// <summary>Ortak veritabanına bağlanılıyor mu? Menüde "Bağlanıyor…" yazar.</summary>
    public static bool Baglaniyor => _baglanma is not null;

    /// <summary>Kayıtlı bağlantı varsa ortak veritabanına arka planda bağlanmaya başlar; pencere bunu beklemeden açılır.</summary>
    private static void OrtagaBaglan()
    {
        if (GizliAyar.Oku(GizliAyar.OrtakBaglanti) is not { } baglanti) return;
        _baglanma = Task.Run<(Veritabani, AracDeposu)?>(() =>
        {
            try
            {
                var db = new OrtakVeritabani(baglanti);
                return (db, new AracDeposu(db.Araclar.Hepsi()));
            }
            catch (BaglantiHatasi) { return null; } // program yerel kayıtlarla çalışır, menüde "Çevrimdışı" yazar
        });
    }

    /// <summary>Pencere açıldıktan sonra çağrılır, bağlantı gelince ortak kayıtlara geçer.</summary>
    public static async Task BaglantiyiBekle()
    {
        if (_baglanma is not { } is_) return;
        await Task.WhenAny(is_);
        BaglantiyiTamamla();
    }

    /// <summary>Bağlantı sürüyorsa bitmesini bekler. Giriş ve yönetimden önce çağrılır, yoksa hesap yanlış veritabanında aranır.</summary>
    public static void BaglantiyiTamamla()
    {
        if (_baglanma is not { } is_) return;
        Cursor.Current = Cursors.WaitCursor;
        try
        {
            var sonuc = is_.GetAwaiter().GetResult();
            if (_baglanma is null) return;
            _baglanma = null;
            if (sonuc is { } s) Uygulama.VeritabaniniDegistir(s.Db, s.Araclar);
        }
        finally
        {
            _baglanma = null;
            Cursor.Current = Cursors.Default;
        }
    }

    /// <summary>Hiçbir ekranın yakalamadığı hata programı kapatmasın.</summary>
    private static void HataGoster(Exception hata) =>
        Kutucuk.Goster(Form.ActiveForm, hata is KayitHatasi ? hata.Message : $"Beklenmeyen bir sorun oldu: {hata.Message}", "otokarşı",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
