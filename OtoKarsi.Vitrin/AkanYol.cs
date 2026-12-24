using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace OtoKarsi.Vitrin;

/// <summary>Logodaki daralan yol. Şeritler izleyene doğru akar.</summary>
public class AkanYol : FrameworkElement
{
    private const int SeritSayisi = 5;
    private const double Ustte = .09, Altta = 1.05, SeritGenisligi = .055; // yolun ve şeridin genişliğe oranı

    private static readonly DependencyProperty IlerlemeProperty = DependencyProperty.Register(
        nameof(Ilerleme), typeof(double), typeof(AkanYol), new FrameworkPropertyMetadata(.35, FrameworkPropertyMetadataOptions.AffectsRender));

    private double Ilerleme => (double)GetValue(IlerlemeProperty);

    public AkanYol()
    {
        ClipToBounds = true;
        Loaded += (_, _) =>
        {
            if (VitrinTema.Hareketli) BeginAnimation(IlerlemeProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1.6)) { RepeatBehavior = RepeatBehavior.Forever });
        };
        Unloaded += (_, _) => BeginAnimation(IlerlemeProperty, null);
    }

    protected override void OnRender(DrawingContext cizim)
    {
        cizim.DrawGeometry((Brush)FindResource("Siyah"), null, Parca(0, 1, 1));
        for (var i = 0; i < SeritSayisi; i++)
        {
            var yer = (i + Ilerleme) / SeritSayisi;
            cizim.DrawGeometry((Brush)FindResource("Vurgu"), null, Parca(Uzaklik(yer), Uzaklik(yer + .5 / SeritSayisi), SeritGenisligi));
        }
    }

    /// <summary>Uzaktaki şeritler sık ve kısa, yakındakiler seyrek ve uzun görünür.</summary>
    private static double Uzaklik(double yer) => Math.Pow(yer, 2.4);

    /// <summary>Yolun iki yükseklik arasında kalan, ortalanmış parçası.</summary>
    private StreamGeometry Parca(double ust, double alt, double oran)
    {
        Point Kose(double y, int yon) => new(ActualWidth / 2 * (1 + yon * oran * (Ustte + (Altta - Ustte) * y)), ActualHeight * y);
        var sekil = new StreamGeometry();
        using (var c = sekil.Open())
        {
            c.BeginFigure(Kose(ust, -1), true, true);
            c.PolyLineTo([Kose(ust, 1), Kose(alt, 1), Kose(alt, -1)], false, false);
        }
        sekil.Freeze();
        return sekil;
    }
}
