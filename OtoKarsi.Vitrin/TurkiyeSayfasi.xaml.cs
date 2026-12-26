using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>İl seçilen Türkiye haritası: ilin önemli yerlerini ve orada ne tarz aracın uygun olduğunu gösterir.</summary>
public partial class TurkiyeSayfasi : UserControl
{
    private const string SehirAyari = "haritaIli";

    private record YerKarti(GezilecekYer Yer, ImageSource? Foto);

    private record KasaSatiri(string Kasa, string Durum, GridLength Dolu, GridLength Bos);

    private readonly Dictionary<string, (System.Windows.Shapes.Path Sekil, TextBlock Yazi, Border Etiket)> _iller = [];
    private string _secili = "";

    public TurkiyeSayfasi()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        HaritayiKur();
        Secim.ItemsSource = SehirRehberi.Iller.Keys.ToList();
        var son = Uygulama.Yerel.Ayarlar.Oku(SehirAyari);
        Secim.SelectedItem = son is not null && SehirRehberi.Iller.ContainsKey(son) ? son : "Elazığ";
    }

    public string Secili => _secili;

    private void HaritayiKur()
    {
        Harita.Width = SehirRehberi.Genislik;
        Harita.Height = SehirRehberi.Yukseklik;
        foreach (var il in SehirRehberi.Iller.Values)
        {
            var sekil = new System.Windows.Shapes.Path { Data = Geometry.Parse(il.Sinir), StrokeLineJoin = PenLineJoin.Round, Cursor = System.Windows.Input.Cursors.Hand, ToolTip = il.Ad };
            AutomationProperties.SetName(sekil, il.Ad);
            var yazi = new TextBlock { Text = il.Ad, FontSize = 11, FontWeight = FontWeights.Normal };
            var etiket = new Border { Child = yazi, CornerRadius = new CornerRadius(4), Padding = new Thickness(4, 0, 4, 1), IsHitTestVisible = false };
            sekil.MouseEnter += (_, _) => Boya(il.Ad);
            sekil.MouseLeave += (_, _) => Boya(il.Ad);
            sekil.MouseLeftButtonUp += (_, _) => Secim.SelectedItem = il.Ad;
            _iller[il.Ad] = (sekil, yazi, etiket);
            var sonsuz = new Size(double.PositiveInfinity, double.PositiveInfinity);
            yazi.Measure(sonsuz);
            // Küçük illerin adı komşusuna taşmasın diye biraz küçülür
            yazi.FontSize = Math.Clamp(11 * sekil.Data.Bounds.Width * .85 / yazi.DesiredSize.Width, 8.5, 11);
            etiket.Measure(sonsuz);
            Canvas.SetLeft(etiket, il.MerkezX - etiket.DesiredSize.Width / 2);
            Canvas.SetTop(etiket, il.MerkezY - etiket.DesiredSize.Height / 2);
            Panel.SetZIndex(etiket, 3); // yazılar bütün illerin üstünde kalır
            Harita.Children.Add(sekil);
            Harita.Children.Add(etiket);
            Boya(il.Ad);
        }
    }

    private void Boya(string il)
    {
        var (sekil, yazi, etiket) = _iller[il];
        var secili = il == _secili;
        // Renkler ada bağlanır, gece/gündüz değişince harita da değişir
        sekil.SetResourceReference(Shape.FillProperty, secili ? "Vurgu" : sekil.IsMouseOver ? "Cizgi4" : "Cizgi3");
        sekil.SetResourceReference(Shape.StrokeProperty, secili || sekil.IsMouseOver ? "VurguYazi" : "Yuzey2");
        sekil.StrokeThickness = secili ? 1.4 : 1;
        Panel.SetZIndex(sekil, secili ? 2 : sekil.IsMouseOver ? 1 : 0);
        yazi.SetResourceReference(TextBlock.ForegroundProperty, secili ? "Siyah" : "Metin");
        yazi.FontWeight = secili ? FontWeights.SemiBold : FontWeights.Normal;
        // Dar illerde yazı sınırdan taşar; seçilince arkasına altın etiket gelir
        if (secili) etiket.SetResourceReference(Border.BackgroundProperty, "Vurgu");
        else etiket.Background = null;
    }

    private void Secim_SelectionChanged(object gonderen, SelectionChangedEventArgs e)
    {
        if (Secim.SelectedItem is not string ad || ad == _secili) return;
        var onceki = _secili;
        _secili = ad;
        if (onceki != "") Boya(onceki);
        Boya(ad);
        if (IsVisible) Uygulama.Yerel.Ayarlar.Yaz(SehirAyari, ad);

        var iklim = SehirOnerisi.Sehirler[ad];
        var oneri = new AracTipiOnerisi(iklim);
        IlAdi.Text = ad;
        Yerler.ItemsSource = SehirRehberi.Iller[ad].Yerler.Select(y => new YerKarti(y, FotoYukle.Ac(y.FotografYolu, 640))).ToList();
        AracOzeti.Text = oneri.Ozet;
        Iklim.Text = $"Yılda ortalama {iklim.DonGunu} gün don, {iklim.SicakGun} gün 30° ve üstü, {iklim.YagisliGun} gün yağış.";
        Kasalar.ItemsSource = oneri.Kasalar.Select(k => new KasaSatiri(k.Kasa, k.Durum,
            new GridLength(k.Puan, GridUnitType.Star), new GridLength(KasaPuani.EnCok - k.Puan, GridUnitType.Star))).ToList();
        Ozellikler.ItemsSource = oneri.Ozellikler.Append(new AranacakOzellik(oneri.Yakit, oneri.YakitNedeni)).ToList();
    }
}
