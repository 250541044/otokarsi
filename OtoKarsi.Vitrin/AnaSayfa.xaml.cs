using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Karşılama sayfası: video, arama, ülkelere göre markalar, şehre göre öneri, kayan araç şeridi.</summary>
public partial class AnaSayfa : UserControl
{
    private record UlkeSekmesi(UlkeGrubu Grup, ImageSource? Bayrak, bool Secili);
    private record MarkaKutusu(Marka Marka, ImageSource? Logo);
    private record OneriSatiri(string Sira, Arac Arac, string Neden);
    private record GunKutusu(string Ad, Geometry Simge, string Aciklama, string Yuksek, string Dusuk);

    private const double KartGenisligi = 330;
    private const string SehirAyari = "sehir", IlkSehir = "Kars";
    private const string Gunes = "M12,7.5 A4.5,4.5 0 1 1 11.99,7.5 M12,2 v2.5 M12,19.5 V22 M2,12 h2.5 M19.5,12 H22 M4.9,4.9 l1.8,1.8 M17.3,17.3 l1.8,1.8 M4.9,19.1 l1.8,-1.8 M17.3,6.7 l1.8,-1.8";
    private const string KarTanesi = "M12,2 V22 M3.3,7 L20.7,17 M20.7,7 L3.3,17 M9,3.5 L12,6 L15,3.5 M9,20.5 L12,18 L15,20.5";
    private const string YagmurBulutu = "M7,15 A4.5,4.5 0 0 1 7.5,6 A6,6 0 0 1 18.5,8 A3.6,3.6 0 0 1 18,15 Z M8,18 l-1,3 M12.5,18 l-1,3 M17,18 l-1,3";

    private static readonly Dictionary<Iklim, string> Simgeler = new()
    {
        [Iklim.SertKis] = KarTanesi,
        [Iklim.Sicak] = Gunes,
        [Iklim.BuyukSehir] = "M3,21 H21 M5,21 V9 H11 V21 M11,21 V4 H19 V21 M7.5,13 h1 M7.5,17 h1 M14,8 h2 M14,12 h2 M14,16 h2",
        [Iklim.Yagisli] = YagmurBulutu,
        [Iklim.Dengeli] = "M20,4 C9,4 4,9 4,15 C4,18 6,20 9,20 C15,20 20,15 20,4 Z M4,21 C7,15 11,11 15,9"
    };

    private static readonly Dictionary<HavaTuru, string> HavaSimgeleri = new()
    {
        [HavaTuru.Acik] = Gunes, [HavaTuru.Yagmurlu] = YagmurBulutu, [HavaTuru.Karli] = KarTanesi,
        [HavaTuru.Bulutlu] = "M7,18 A4.5,4.5 0 0 1 7.5,9 A6,6 0 0 1 18.5,11 A3.6,3.6 0 0 1 18,18 Z",
        [HavaTuru.Sisli] = "M4,7 H20 M7,11 H22 M2,15 H17 M6,19 H20"
    };

    private readonly FrameworkElement[] _bolumler;
    private AnimationClock? _seritSaati;
    private bool _geceVideosu, _videoHazir, _fareSeritte;

    public event Action<string>? AramaIstendi;
    public event Action<string>? MarkaIstendi;
    public event Action<int>? KarsilastirIstendi;
    public event Action<Ilan>? IlanIstendi;

    public AnaSayfa()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        _bolumler = [MarkaBolumu, SehirBolumu, SeritBolumu, AiBolumu];
        if (VitrinTema.Hareketli) foreach (var b in _bolumler) b.Opacity = 0; // ekrana girince belirir

        Ulkeler.ItemsSource = MarkaListesi.Gruplar.Select(g => new UlkeSekmesi(g, FotoYukle.Ac(MarkaListesi.BayrakYolu(g.Kod), 60), g.Kod == "jp")).ToList();
        GrubuGoster(MarkaListesi.Gruplar[0]);
        Sehir.ItemsSource = Iller.Hepsi;
        Sehir.SelectedItem = Uygulama.Yerel.Ayarlar.Oku(SehirAyari) is { } kayitli && SehirOnerisi.Sehirler.ContainsKey(kayitli) ? kayitli : IlkSehir;
        AraclariYenile();
        Oneri.IlanIstendi += ilan => IlanIstendi?.Invoke(ilan);
        Oneri.ModelIstendi += arac => AramaIstendi?.Invoke(arac.TamAd);

        TemaDegisti();
        IsVisibleChanged += (_, _) =>
        {
            VideoyuAyarla();
            SeridiAyarla();
            if (IsVisible) HavayiYenile();
        };
    }

    /// <summary>Araç eklenip silinince şerit ve öneriler yenilenir.</summary>
    public void AraclariYenile()
    {
        var kartlar = Uygulama.Araclar.Hepsi.DistinctBy(a => a.Marka).Where(a => a.Resim != "")
            .Select(a => new AracKarti(a, true, id => KarsilastirIstendi?.Invoke(id)) { FotoYuksekligi = 190, FotoPiksel = 520 }).ToList();
        // Aynı şerit iki kez yan yana durur; ilki tamamen kayınca başa dönülür ve geçiş belli olmaz
        foreach (var serit in new[] { Serit1, Serit2 })
        {
            serit.ItemTemplate = (DataTemplate)FindResource("AracKarti");
            serit.ItemContainerStyle ??= new Style(typeof(ContentPresenter)) { Setters = { new Setter(WidthProperty, KartGenisligi) } };
            serit.ItemsSource = kartlar;
        }
        OnerileriYenile();
        Oneri.Temizle();

        if (!VitrinTema.Hareketli || kartlar.Count == 0) return;
        var genislik = kartlar.Count * KartGenisligi;
        var kayma = new DoubleAnimation(0, -genislik, TimeSpan.FromSeconds(genislik / 45)) { RepeatBehavior = RepeatBehavior.Forever };
        _seritSaati = kayma.CreateClock();
        SeritKayma.ApplyAnimationClock(TranslateTransform.XProperty, _seritSaati);
        SeridiAyarla();
    }

    public void KarsilastirmayiYenile()
    {
        foreach (var kart in Serit1.Items.OfType<AracKarti>()) kart.DugmeyiYenile();
    }

    public void TemaDegisti()
    {
        VideoKunyesi.Text = Renkler.Gece ? "Video: Nelemson G · Pexels · Tokyo" : "Video: Mohith Reddy · Pexels · Japonya";
        Kapak.Source = Renkler.Gece ? FotoYukle.Ac(VideoYolu("gece.jpg")) : null;
        VideoyuAyarla();
    }

    /// <summary>İlan ya da veritabanı değişince eski yapay zekâ önerisi kaldırılır.</summary>
    public void OneriyiTemizle() => Oneri.Temizle();

    public void BasaDon() => Kaydirma.ScrollToTop();

    public void MarkalaraGit()
    {
        UpdateLayout();
        Belir(MarkaBolumu);
        Kaydirma.ScrollToVerticalOffset(MarkaBolumu.TranslatePoint(new Point(0, Kaydirma.VerticalOffset), Kaydirma).Y - 32);
    }

    /// <summary>Bütün bölümleri beklemeden gösterir (ekran görüntüsü almak için).</summary>
    public void HepsiniGoster()
    {
        foreach (var b in _bolumler)
        {
            b.BeginAnimation(OpacityProperty, null);
            b.Opacity = 1;
            b.RenderTransform = Transform.Identity;
        }
    }

    // ---------- Video ----------

    private static string VideoYolu(string dosya) => Path.Combine(AracDeposu.KaynakKlasoru, "Video", dosya);

    /// <summary>Sayfa görünürken temaya uygun videoyu oynatır, gizlenince durdurur.</summary>
    private void VideoyuAyarla()
    {
        if (!IsVisible || !VitrinTema.Hareketli)
        {
            if (_videoHazir) Video.Pause();
            return;
        }
        if (!_videoHazir || _geceVideosu != Renkler.Gece)
        {
            _videoHazir = true;
            _geceVideosu = Renkler.Gece;
            Video.Source = new Uri(VideoYolu(Renkler.Gece ? "gece.mp4" : "gunduz.mp4"));
        }
        Video.Play();
    }

    private void Video_MediaEnded(object gonderen, RoutedEventArgs e)
    {
        Video.Position = TimeSpan.Zero;
        Video.Play();
    }

    // ---------- Arama ----------

    private void Ara_Click(object gonderen, RoutedEventArgs e) => AramaIstendi?.Invoke(Arama.Text);
    private void Hepsi_Click(object gonderen, RoutedEventArgs e) => AramaIstendi?.Invoke("");
    private void Arama_TextChanged(object gonderen, TextChangedEventArgs e) => Ipucu.Visibility = Arama.Text == "" ? Visibility.Visible : Visibility.Hidden;

    private void Arama_KeyDown(object gonderen, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AramaIstendi?.Invoke(Arama.Text);
    }

    // ---------- Markalar ve şehir ----------

    private void Ulke_Click(object gonderen, RoutedEventArgs e) => GrubuGoster(((UlkeSekmesi)((FrameworkElement)gonderen).DataContext).Grup);

    private void GrubuGoster(UlkeGrubu grup)
    {
        GrupBasligi.Text = grup.Baslik;
        Markalar.ItemsSource = MarkaListesi.Hepsi.Where(m => m.Grup == grup.Kod).Select(m => new MarkaKutusu(m, FotoYukle.Ac(m.LogoYolu, 160))).ToList();
    }

    private void Marka_Click(object gonderen, RoutedEventArgs e) => MarkaIstendi?.Invoke(((MarkaKutusu)((FrameworkElement)gonderen).DataContext).Marka.Ad);
    private void Oneri_Click(object gonderen, RoutedEventArgs e) => AramaIstendi?.Invoke(((OneriSatiri)((FrameworkElement)gonderen).DataContext).Arac.TamAd);
    private void Sehir_SelectionChanged(object gonderen, SelectionChangedEventArgs e)
    {
        OnerileriYenile();
        if (!IsVisible) return; // açılıştaki ilk seçim
        Uygulama.Yerel.Ayarlar.Yaz(SehirAyari, (string)Sehir.SelectedItem);
        HavayiYenile();
    }

    private void OnerileriYenile()
    {
        if (Sehir.SelectedItem is not string sehir) return;
        var profil = SehirOnerisi.ProfilGetir(sehir);
        var iklim = SehirOnerisi.Sehirler[sehir];
        SehirAdi.Text = sehir;
        IklimOlcumu.Text = $"Yılda ortalama {iklim.DonGunu} gün don, {iklim.SicakGun} gün 30° ve üstü, {iklim.YagisliGun} gün yağış.";
        IklimBasligi.Text = profil.Baslik;
        IklimEtiketi.Text = profil.Etiket;
        IklimSimgesi.Data = Geometry.Parse(Simgeler[iklim.Iklim]);
        Oneriler.ItemsSource = SehirOnerisi.Oner(sehir, Uygulama.Araclar.Hepsi)
            .Select((a, i) => new OneriSatiri($"0{i + 1}", a, $"{profil.Neden} · {a.YakitMetni}")).ToList();
    }

    /// <summary>Seçili şehrin canlı havasını gösterir. İnternet yoksa öneri kayıtlı iklim verisiyle çalışmaya devam eder.</summary>
    private async void HavayiYenile()
    {
        var sehir = (string)Sehir.SelectedItem;
        if (Gunler.Tag as string != sehir) // başka şehrin havası ekranda kalmasın
        {
            HavaMetni.Text = "Hava durumu alınıyor...";
            Gunler.Visibility = YolBilgisi.Visibility = Visibility.Collapsed;
        }
        var hava = await Uygulama.HavaDurumu.Getir(SehirOnerisi.Sehirler[sehir]).ConfigureAwait(false);
        // Pencere daha açılırken cevap başka iş parçacığında gelebilir, ekrana yalnızca kendi iş parçacığından yazılır
        await Dispatcher.InvokeAsync(() => HavayiYaz(sehir, hava));
    }

    private void HavayiYaz(string sehir, Hava? hava)
    {
        if ((string)Sehir.SelectedItem != sehir) return; // beklerken başka şehir seçildi

        Gunler.Tag = hava is null ? null : sehir;
        Gunler.Visibility = YolBilgisi.Visibility = hava is null ? Visibility.Collapsed : Visibility.Visible;
        if (hava is null)
        {
            HavaMetni.Text = "Canlı hava durumuna ulaşılamadı. Öneri kayıtlı iklim verisine göre yapıldı.";
            return;
        }
        HavaMetni.Text = $"Şu an {Derece(hava.Sicaklik)}, {hava.Durum} · hissedilen {Derece(hava.Hissedilen)}";
        YolBilgisi.Text = hava.YolBilgisi;
        Gunler.ItemsSource = hava.Gunler.Select((g, i) => new GunKutusu(i == 0 ? "Bugün" : g.Gun.ToString("ddd"),
            Geometry.Parse(HavaSimgeleri[g.Tur]), g.Gun.ToString("d MMMM dddd"), Derece(g.EnYuksek), $"  {Derece(g.EnDusuk)}")).ToList();
    }

    // Yuvarlanınca "-0°" yazmasın
    private static string Derece(double deger) => $"{(int)Math.Round(deger)}°";

    // ---------- Hareketler ----------

    private void Serit_MouseEnter(object gonderen, MouseEventArgs e) => SeridiAyarla(fare: true);
    private void Serit_MouseLeave(object gonderen, MouseEventArgs e) => SeridiAyarla(fare: false);

    /// <summary>Araç şeridi yalnızca ekranda görünürken ve fare üstünde değilken kayar; görünmeyen şerit bilgisayarı yormaz.</summary>
    private void SeridiAyarla(bool? fare = null)
    {
        _fareSeritte = fare ?? _fareSeritte;
        if (_seritSaati?.Controller is not { } saat) return;
        var ust = SeritBolumu.TranslatePoint(new Point(), Kaydirma).Y;
        if (IsVisible && !_fareSeritte && ust < Kaydirma.ViewportHeight && ust + SeritBolumu.ActualHeight > 0) saat.Resume();
        else saat.Pause();
    }

    private void Kaydirma_ScrollChanged(object gonderen, ScrollChangedEventArgs e)
    {
        if (_bolumler is null) return;
        SeridiAyarla();
        foreach (var b in _bolumler)
            if (b.Opacity == 0 && b.TranslatePoint(new Point(), Kaydirma).Y < Kaydirma.ViewportHeight - 60) Belir(b);
    }

    private static void Belir(FrameworkElement bolum)
    {
        if (bolum.Opacity > 0) return;
        var yumusak = new CubicEase { EasingMode = EasingMode.EaseOut };
        var kayma = new TranslateTransform();
        bolum.RenderTransform = kayma;
        kayma.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(48, 0, TimeSpan.FromSeconds(.6)) { EasingFunction = yumusak });
        bolum.BeginAnimation(OpacityProperty, new DoubleAnimation(.01, 1, TimeSpan.FromSeconds(.6)) { EasingFunction = yumusak });
    }
}
