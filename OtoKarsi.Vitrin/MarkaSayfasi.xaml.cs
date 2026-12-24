using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Bir markanın sayfası: şehir fotoğrafı, parlayan logo, dalgalanan bayrak ve modeller.</summary>
public partial class MarkaSayfasi : UserControl
{
    private record KasaSecenegi(string Ad, bool Secili);
    private const string Tumu = "Tümü";

    private List<Arac> _araclar = [];

    public event Action? AnaSayfaIstendi;
    public event Action? MarkalarIstendi;
    public event Action<int>? KarsilastirIstendi;

    public string MarkaAdi { get; private set; } = "";

    public MarkaSayfasi()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        if (!VitrinTema.Hareketli) return;
        var yumusak = new SineEase { EasingMode = EasingMode.EaseInOut };
        Hale.BeginAnimation(DropShadowEffect.BlurRadiusProperty,
            new DoubleAnimation(45, 110, TimeSpan.FromSeconds(1.6)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = yumusak });
        // Parıltı logonun üstünden geçer, sonra kısa süre bekler
        Isilti.Visibility = Visibility.Visible;
        IsiltiKayma.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromSeconds(3.2),
            RepeatBehavior = RepeatBehavior.Forever,
            KeyFrames =
            {
                new DiscreteDoubleKeyFrame(-160, KeyTime.FromPercent(0)),
                new EasingDoubleKeyFrame(300, KeyTime.FromPercent(.55), yumusak),
                new DiscreteDoubleKeyFrame(300, KeyTime.FromPercent(1))
            }
        });
    }

    public void Goster(string markaAdi)
    {
        MarkaAdi = markaAdi;
        _araclar = Uygulama.Araclar.Hepsi.Where(a => a.Marka == markaAdi).ToList();
        var m = MarkaListesi.Bul(markaAdi, _araclar.FirstOrDefault()?.Ulke ?? "");

        Konum.Text = $"  /  {m.Ad}";
        Ad.Text = m.Ad;
        Sehir.Text = m.Sehir == "" ? "" : m.Sehir + " · ";
        Ulke.Text = m.Ulke;
        Kurulus.Text = (m.Kurulus == "" ? "" : m.Kurulus + " · ") + $"{_araclar.Count} model";
        Kunye.Text = m.FotografKunyesi == "" ? "" : $"Fotoğraf: {m.FotografKunyesi}";
        SehirFotosu.Kaynak = m.Foto == "" ? null : FotoYukle.Ac(m.FotoYolu);
        SehirFotosu.KonumY = m.FotoKonum;
        Logo.Source = m.Logo == "" ? null : FotoYukle.Ac(m.LogoYolu);
        Bayrak.Goster(FotoYukle.Ac(MarkaListesi.BayrakYolu(m.Bayrak)));

        Kasalar.ItemsSource = _araclar.Select(a => a.Kasa).Distinct().Prepend(Tumu).Select(k => new KasaSecenegi(k, k == Tumu)).ToList();
        ModelleriGoster(Tumu);
        Kaydirma.ScrollToTop();
    }

    public void KarsilastirmayiYenile()
    {
        foreach (var kart in Modeller.Items.OfType<AracKarti>()) kart.DugmeyiYenile();
    }

    private void ModelleriGoster(string kasa) => Modeller.ItemsSource = _araclar.Where(a => kasa == Tumu || a.Kasa == kasa)
        .Select(a => new AracKarti(a, false, id => KarsilastirIstendi?.Invoke(id))).ToList();

    /// <summary>Kartlar en az 330 birim genişlikte kalacak kadar sütun açılır.</summary>
    private static void SutunSayisiniAyarla(UniformGrid izgara) => izgara.Columns = Math.Clamp((int)(izgara.ActualWidth / 330), 1, 3);

    private void Izgara_Loaded(object gonderen, RoutedEventArgs e) => SutunSayisiniAyarla((UniformGrid)gonderen);
    private void Izgara_SizeChanged(object gonderen, SizeChangedEventArgs e) => SutunSayisiniAyarla((UniformGrid)gonderen);
    private void Kasa_Click(object gonderen, RoutedEventArgs e) => ModelleriGoster(((KasaSecenegi)((FrameworkElement)gonderen).DataContext).Ad);
    private void AnaSayfa_Click(object gonderen, RoutedEventArgs e) => AnaSayfaIstendi?.Invoke();
    private void Markalar_Click(object gonderen, RoutedEventArgs e) => MarkalarIstendi?.Invoke();
}
