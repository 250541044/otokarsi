using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OtoKarsi.Vitrin;

/// <summary>Resim dosyalarını kilitlemeden ve gereken boyutta açar.</summary>
public static class FotoYukle
{
    public static ImageSource? Ac(string yol, int genislik = 0) => File.Exists(yol) ? Ac(r => r.UriSource = new Uri(yol), genislik) : null;

    public static ImageSource? Ac(byte[] veri, int genislik = 0) => Ac(r => r.StreamSource = new MemoryStream(veri), genislik);

    private static ImageSource? Ac(Action<BitmapImage> kaynak, int genislik)
    {
        try
        {
            var resim = new BitmapImage();
            resim.BeginInit();
            resim.CacheOption = BitmapCacheOption.OnLoad;
            resim.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            resim.DecodePixelWidth = genislik;
            kaynak(resim);
            resim.EndInit();
            resim.Freeze();
            return resim;
        }
        catch (Exception hata) when (hata is NotSupportedException or FileFormatException or IOException) { return null; }
    }
}

/// <summary>Alanı dolduran fotoğraf; KonumY dikeyde hangi yüzdenin görüneceğini seçer (sitedeki object-position gibi).</summary>
public class KapakFoto : FrameworkElement
{
    public static readonly DependencyProperty KaynakProperty = DependencyProperty.Register(nameof(Kaynak), typeof(ImageSource), typeof(KapakFoto),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty KonumYProperty = DependencyProperty.Register(nameof(KonumY), typeof(double), typeof(KapakFoto),
        new FrameworkPropertyMetadata(50.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public KapakFoto()
    {
        ClipToBounds = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    public ImageSource? Kaynak { get => (ImageSource?)GetValue(KaynakProperty); set => SetValue(KaynakProperty, value); }
    public double KonumY { get => (double)GetValue(KonumYProperty); set => SetValue(KonumYProperty, value); }

    protected override void OnRender(DrawingContext cizim)
    {
        if (Kaynak is null || Kaynak.Width == 0) return;
        var oran = Math.Max(ActualWidth / Kaynak.Width, ActualHeight / Kaynak.Height);
        double g = Kaynak.Width * oran, y = Kaynak.Height * oran;
        cizim.DrawImage(Kaynak, new Rect((ActualWidth - g) / 2, (ActualHeight - y) * KonumY / 100, g, y));
    }
}
