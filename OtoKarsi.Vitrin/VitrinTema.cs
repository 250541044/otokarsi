using System.Windows;
using System.Windows.Media;

namespace OtoKarsi.Vitrin;

/// <summary>Vitrin sayfalarının renk ve stillerini kurar, gece/gündüz geçişini yapar.</summary>
public static class VitrinTema
{
    // Sayfalar WinForms penceresinin içinde durduğu için renkler ortak bir sözlükte tutulur ve her sayfaya bağlanır
    private static readonly ResourceDictionary Sozluk = new();

    /// <summary>Windows'ta animasyonlar kapalıysa sayfalar da hareketsiz durur.</summary>
    public static bool Hareketli => SystemParameters.ClientAreaAnimation;

    internal static void Bagla(FrameworkElement sayfa) => sayfa.Resources.MergedDictionaries.Add(Sozluk);

    public static void Uygula(bool gece)
    {
        if (Application.Current is null)
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Application.Current!.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/OtoKarsi.Vitrin;component/Stiller.xaml", UriKind.Relative) });
        }
        Renkler.Sec(gece);

        var yeni = new ResourceDictionary();
        foreach (var ad in Renkler.Adlar) yeni[ad] = Dondur(new SolidColorBrush(Renk(Renkler.Kod(ad))));

        // Videonun ve şehir fotoğrafının üstündeki perdeler zemin renginden türetilir
        var z = Renk(Renkler.Kod("Zemin"));
        yeni["PerdeUst"] = Gecis(new Point(0, 0), new Point(0, 1), gece
            ? [(0, Saydam(z, .6)), (.45, Saydam(z, .35)), (.8, Saydam(z, .75)), (1, z)]
            : [(0, Saydam(z, .5)), (.45, Saydam(z, .25)), (.8, Saydam(z, .7)), (1, z)]);
        yeni["PerdeOrta"] = Dondur(new RadialGradientBrush(Saydam(z, gece ? .72 : .82), Saydam(z, 0))
            { Center = new Point(.5, .38), GradientOrigin = new Point(.5, .38), RadiusX = .48, RadiusY = .42 });
        yeni["PerdeAlt"] = Gecis(new Point(0, 0), new Point(0, 1), [(.5, Saydam(z, 0)), (1, z)]);
        yeni["PerdeSol"] = Gecis(new Point(0, 0), new Point(1, 0), gece
            ? [(0, Saydam(z, .85)), (.6, Saydam(z, .1))]
            : [(0, Saydam(z, .96)), (.38, Saydam(z, .84)), (.7, Saydam(z, .1))]); // açık perde, koyu yazı fotoğrafın üstünde okunsun
        yeni["PerdeSolKenar"] = Gecis(new Point(0, 0), new Point(1, 0), [(0, z), (1, Saydam(z, 0))]);
        yeni["PerdeSag"] = Gecis(new Point(1, 0), new Point(0, 0), [(0, z), (1, Saydam(z, 0))]);

        if (Sozluk.MergedDictionaries.Count == 0) Sozluk.MergedDictionaries.Add(yeni);
        else Sozluk.MergedDictionaries[0] = yeni;
    }

    private static Color Renk(string kod) => (Color)ColorConverter.ConvertFromString(kod);

    private static Color Saydam(Color c, double oran) => Color.FromArgb((byte)(oran * 255), c.R, c.G, c.B);

    private static Brush Gecis(Point bas, Point son, (double Yer, Color Renk)[] duraklar) =>
        Dondur(new LinearGradientBrush(new GradientStopCollection(duraklar.Select(d => new GradientStop(d.Renk, d.Yer))), bas, son));

    private static T Dondur<T>(T nesne) where T : Freezable
    {
        nesne.Freeze();
        return nesne;
    }
}
