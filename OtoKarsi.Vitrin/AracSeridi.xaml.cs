using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Karşılaştırma sayfasının üstü: üç araç yuvası. Araç azken altında hazır karşılaştırmalar ya da rakip önerileri durur.</summary>
public partial class AracSeridi : UserControl
{
    private record Yuva(int Sira, Arac? Arac, string Kira, string KiraBilgisi)
    {
        public int No => Sira + 1;
        public bool Dolu => Arac is not null;
        public bool Bos => Arac is null;
        public string Marka => Arac?.Marka.ToUpperInvariant() ?? "";
        public string Model => Arac?.Model ?? "";
        public string Bilgi => Arac is null ? "" : $"{Arac.Kasa} · {Arac.YakitMetni} · {Arac.Beygir:N0} hp";
        public string Kunye => Arac is null ? "" : Arac.FotografKunyesi == "" ? "Fotoğraf yok" : $"Foto: {Arac.FotografKunyesi}";
        public ImageSource? Foto => Arac is null ? null : FotoAc(Arac, 760);
        public string BosBaslik => $"{No}. aracı seç";
        public string BosBilgi => Sira < 2 ? "Marka, model ya da kasaya göre bul" : "İstersen üçüncü araç";
    }

    /// <param name="Araclar">Karta basınca karşılaştırmada olacak araçlar.</param>
    private record Hazir(string Ad, string Bilgi, ImageSource? Foto1, ImageSource? Foto2, int[] Araclar)
    {
        public bool Iki => Foto2 is not null;
    }

    private static readonly (string, string)[] Eslesmeler =
    [
        ("Toyota Corolla", "Honda Civic"), ("Togg T10X", "Tesla Model Y"), ("Renault Clio", "Peugeot 208"),
        ("Hyundai Tucson", "Kia Sportage"), ("BMW 3 Serisi", "Mercedes-Benz C-Serisi"), ("Fiat Egea", "Škoda Octavia")
    ];

    /// <summary>Yuvanın sırası: araç seçme penceresi o yuva için açılır.</summary>
    public event Action<int>? SecIstendi;
    public event Action<int>? CikarIstendi;
    public event Action<int[]>? HazirSecildi;

    public AracSeridi()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
    }

    /// <param name="ilanlar">Yayındaki ilanlar. Okunamadıysa null.</param>
    public void Goster(IReadOnlyList<Arac> araclar, IReadOnlyList<Ilan>? ilanlar)
    {
        Yuvalar.ItemsSource = Enumerable.Range(0, Uygulama.EnFazlaKarsilastirma).Select(i => YuvaYap(i, i < araclar.Count ? araclar[i] : null, ilanlar)).ToList();
        VsYak(Vs1, araclar.Count >= 2);
        VsYak(Vs2, araclar.Count >= 3);

        HazirAlani.Visibility = araclar.Count < 2 ? Visibility.Visible : Visibility.Collapsed;
        if (araclar.Count >= 2) return;
        HazirBaslik.Text = araclar.Count == 0 ? "Hazır karşılaştırmalar" : $"{araclar[0].TamAd} için rakipler";
        Hazirlar.ItemsSource = araclar.Count == 0 ? HazirEslesmeler() : Rakipler(araclar[0]);
    }

    /// <summary>Verilen genişlikte içeriğin tamamını gösteren yükseklik.</summary>
    public double GerekenYukseklik(double genislik)
    {
        UpdateLayout();
        Measure(new Size(genislik, double.PositiveInfinity));
        return DesiredSize.Height;
    }

    /// <summary>İki yanı da doluysa altın, değilse soluk.</summary>
    private static void VsYak(Border rozet, bool dolu)
    {
        rozet.SetResourceReference(Border.BorderBrushProperty, dolu ? "Vurgu" : "Cizgi4");
        ((TextBlock)rozet.Child).SetResourceReference(TextBlock.ForegroundProperty, dolu ? "VurguYazi" : "Soluk");
    }

    private static Yuva YuvaYap(int sira, Arac? arac, IReadOnlyList<Ilan>? ilanlar)
    {
        if (arac is null) return new Yuva(sira, null, "", "");
        var kendi = ilanlar?.Where(i => i.AracId == arac.Id).ToList() ?? [];
        if (kendi.Count == 0) return new Yuva(sira, arac, ilanlar is null ? "Bağlantı yok" : "Şu an ilanı yok", $"Araç değeri ₺ {arac.Fiyat:N0} (örnek)");
        var musait = kendi.Count(i => !i.Kirada);
        return new Yuva(sira, arac, $"₺ {kendi.Min(i => i.Fiyat):N0} / gün", $"{kendi.Count} ilan · {musait} müsait");
    }

    private static List<Hazir> HazirEslesmeler() =>
        (from e in Eslesmeler
         let a = Uygulama.Araclar.Hepsi.FirstOrDefault(x => x.TamAd == e.Item1)
         let b = Uygulama.Araclar.Hepsi.FirstOrDefault(x => x.TamAd == e.Item2)
         where a is not null && b is not null
         select new Hazir($"{a.Model} vs {b.Model}", a.Kasa == b.Kasa ? a.Kasa : $"{a.Kasa}, {b.Kasa}", FotoAc(a, 160), FotoAc(b, 160), [a.Id, b.Id])).ToList();

    /// <summary>Aynı kasadaki, değeri en yakın modeller.</summary>
    private static List<Hazir> Rakipler(Arac arac) =>
        Uygulama.Araclar.Hepsi.Where(a => a.Kasa == arac.Kasa && a.Id != arac.Id).OrderBy(a => Math.Abs(a.Fiyat - arac.Fiyat)).Take(6)
            .Select(a => new Hazir(a.TamAd, $"{a.Kasa} · {a.YakitMetni}", FotoAc(a, 160), null, [arac.Id, a.Id])).ToList();

    private static ImageSource? FotoAc(Arac a, int genislik) => a.Resim == "" ? null : FotoYukle.Ac(a.ResimYolu, genislik);

    private void Sec_Click(object gonderen, RoutedEventArgs e) => SecIstendi?.Invoke(((Yuva)((FrameworkElement)gonderen).DataContext).Sira);
    private void Cikar_Click(object gonderen, RoutedEventArgs e) => CikarIstendi?.Invoke(((Yuva)((FrameworkElement)gonderen).DataContext).Arac!.Id);
    private void Hazir_Click(object gonderen, RoutedEventArgs e) => HazirSecildi?.Invoke(((Hazir)((FrameworkElement)gonderen).DataContext).Araclar);
}
