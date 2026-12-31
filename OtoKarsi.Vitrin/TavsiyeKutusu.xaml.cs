using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Karşılaştırmadaki "Bence bu" kutusu: önerilen araç, nedenleri, puanlar ve diğerlerinin iyi olduğu yönler.</summary>
public partial class TavsiyeKutusu : UserControl
{
    /// <summary>Kutunun yüksekliği değişmiş olabilir.</summary>
    public event Action? Degisti;

    private IReadOnlyList<Arac> _araclar = [];
    private IReadOnlyDictionary<int, ModelIlanlari>? _ilanlar;
    private Olcut? _onemli;

    public TavsiyeKutusu()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        YonEkle("Hepsi eşit", null);
        foreach (var olcut in Tavsiye.Olcutler) YonEkle(olcut.Ad, olcut);
        ((RadioButton)Yonler.Children[0]).IsChecked = true;
    }

    /// <param name="araclar">En az iki araç.</param>
    /// <param name="ilanlar">Modellerin günlük kiraları. İlanlar okunamadıysa null.</param>
    public void Goster(IReadOnlyList<Arac> araclar, IReadOnlyDictionary<int, ModelIlanlari>? ilanlar)
    {
        (_araclar, _ilanlar) = (araclar, ilanlar);
        Ciz();
    }

    /// <summary>Verilen genişlikte içeriğin tamamını gösteren yükseklik.</summary>
    public double GerekenYukseklik(double genislik)
    {
        UpdateLayout(); // yeni eklenen satırlar da ölçülsün, yoksa eski yükseklik döner
        Measure(new Size(genislik, double.PositiveInfinity));
        return DesiredSize.Height;
    }

    private void YonEkle(string ad, Olcut? olcut)
    {
        var dugme = new RadioButton { Content = ad, GroupName = "Yon", Style = (Style)FindResource("Cip"), Height = 36 };
        dugme.Checked += (_, _) =>
        {
            _onemli = olcut;
            Ciz();
        };
        Yonler.Children.Add(dugme);
    }

    private void Ciz()
    {
        if (_araclar.Count < 2) return;
        var t = new Tavsiye(_araclar, OlcutBilgisi.Hazirla(_araclar, Uygulama.Araclar, _ilanlar), _onemli);
        UstYazi.Text = t.AzFarkla ? "Az farkla, bence bu" : "Bence bu";
        Onerilen.Text = t.Onerilen.TamAd;
        Nedenler.ItemsSource = t.Nedenler.Count > 0 ? t.Nedenler : ["Puanlar birbirine çok yakın, gönlüne yatanı seçebilirsin"];

        PuanBasligi.Text = $"{(_onemli is null ? "Genel" : _onemli.Ad)} puanı (100 üzerinden)";
        Puanlar.Children.Clear();
        foreach (var p in t.Siralama) Puanlar.Children.Add(PuanSatiri(p, p.Arac == t.Onerilen));

        Digerleri.Children.Clear();
        foreach (var (arac, yon, neden) in t.Digerleri)
        {
            var satir = new TextBlock { FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
            satir.SetResourceReference(TextBlock.ForegroundProperty, "Metin3");
            satir.Inlines.Add(new Run { Text = arac.TamAd, FontWeight = FontWeights.SemiBold });
            satir.Inlines.Add(new Run { Text = yon is null ? ": bu listede öne geçtiği bir yön yok." : $": önceliğin \"{yon}\" ise buna bak. {neden}." });
            Digerleri.Children.Add(satir);
        }
        Degisti?.Invoke();
    }

    private static FrameworkElement PuanSatiri(AracPuani p, bool onerilen)
    {
        var ad = new TextBlock { Text = p.Arac.TamAd, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = onerilen ? FontWeights.SemiBold : FontWeights.Normal };
        ad.SetResourceReference(TextBlock.ForegroundProperty, onerilen ? "Metin" : "Metin2");
        var puan = new TextBlock { Text = p.Puan.ToString(), FontSize = 14, FontWeight = FontWeights.SemiBold };
        puan.SetResourceReference(TextBlock.ForegroundProperty, onerilen ? "VurguYazi" : "Metin2");
        DockPanel.SetDock(puan, Dock.Right);
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
        ust.Children.Add(puan);
        ust.Children.Add(ad);

        var dolu = new Border { CornerRadius = new CornerRadius(4) };
        dolu.SetResourceReference(Border.BackgroundProperty, onerilen ? "Vurgu" : "Soluk");
        var cubuk = new Grid
        {
            Height = 8,
            ColumnDefinitions = { new ColumnDefinition { Width = new GridLength(p.Puan, GridUnitType.Star) }, new ColumnDefinition { Width = new GridLength(100 - p.Puan, GridUnitType.Star) } }
        };
        cubuk.Children.Add(dolu);
        var zemin = new Border { CornerRadius = new CornerRadius(4), Child = cubuk };
        zemin.SetResourceReference(Border.BackgroundProperty, "Yuzey3");
        return new StackPanel { Margin = new Thickness(0, 0, 0, 14), Children = { ust, zemin } };
    }
}
