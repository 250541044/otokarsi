using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OtoKarsi.Vitrin;

/// <summary>Bayrağı dikey dilimlere bölüp her dilimi sinüs dalgasıyla oynatır; ışık ve gölge dalgayla birlikte kayar.</summary>
public class DalgaliBayrak : FrameworkElement
{
    private const int DilimSayisi = 100;
    private const double DalgaSuresi = 2.6;   // saniye
    private const double DalgaBoyu = 0.95;    // bayrağın enine sığan dalga sayısı

    private readonly List<ImageSource> _dilimler = [];
    private readonly Brush[] _golgeler = Tonlar(Colors.Black, 0.34), _isiklar = Tonlar(Colors.White, 0.22);
    private TimeSpan _an;

    public DalgaliBayrak() => IsVisibleChanged += (_, _) =>
    {
        CompositionTarget.Rendering -= Kare;
        if (IsVisible && VitrinTema.Hareketli) CompositionTarget.Rendering += Kare;
    };

    public void Goster(ImageSource? bayrak)
    {
        _dilimler.Clear();
        if (bayrak is BitmapSource b)
        {
            for (var i = 0; i < DilimSayisi; i++)
            {
                int x = i * b.PixelWidth / DilimSayisi, son = (i + 1) * b.PixelWidth / DilimSayisi;
                var dilim = new CroppedBitmap(b, new Int32Rect(x, 0, son - x, b.PixelHeight));
                dilim.Freeze();
                _dilimler.Add(dilim);
            }
        }
        InvalidateVisual();
    }

    private void Kare(object? gonderen, EventArgs e)
    {
        var an = ((RenderingEventArgs)e).RenderingTime;
        if (an == _an) return;
        _an = an;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext cizim)
    {
        if (_dilimler.Count == 0) return;
        double en = ActualWidth / DilimSayisi, dalga = ActualHeight * 0.075, boy = ActualHeight - 2 * dalga;
        for (var i = 0; i < DilimSayisi; i++)
        {
            var oran = i / (double)(DilimSayisi - 1);
            var aci = 2 * Math.PI * (oran * DalgaBoyu - _an.TotalSeconds / DalgaSuresi);
            // Direk tarafı (sol) neredeyse sabit, uç tarafı daha çok oynar
            var y = dalga + Math.Sin(aci) * dalga * (0.25 + 0.75 * oran);
            var kutu = new Rect(i * en, y, en + 0.7, boy); // 0,7: dilimler arasında çizgi görünmesin
            cizim.DrawImage(_dilimler[i], kutu);
            var egim = Math.Cos(aci);
            var ton = egim > 0 ? _golgeler : _isiklar;
            cizim.DrawRectangle(ton[(int)(Math.Abs(egim) * (ton.Length - 1))], null, kutu);
        }
    }

    private static Brush[] Tonlar(Color renk, double enCok) => Enumerable.Range(0, 32).Select(i =>
    {
        var firca = new SolidColorBrush(Color.FromArgb((byte)(255 * enCok * i / 31), renk.R, renk.G, renk.B));
        firca.Freeze();
        return (Brush)firca;
    }).ToArray();
}
