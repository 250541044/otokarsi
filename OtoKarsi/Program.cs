using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Pencereler;

namespace OtoKarsi;

public static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Hazirla(Path.Combine(AppContext.BaseDirectory, "otokarsi-veri.db"));
        Application.Run(new AnaForm());
    }

    /// <summary>Dil, yazı tipi, veritabanı ve temayı kurar.</summary>
    public static void Hazirla(string veritabaniYolu)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = tr;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = tr;

        Localizer.Active = new TurkceMetinler();
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 10F);

        Uygulama.Baslat(veritabaniYolu);
        Tema.Uygula(Uygulama.Db.Ayarlar.Oku("tema") != "gunduz");
    }
}
