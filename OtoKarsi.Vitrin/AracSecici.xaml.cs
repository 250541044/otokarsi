using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Karşılaştırılacak araçları seçme ekranı: arama, marka ve kasa süzgeci, fotoğraflı modeller, altta seçilen üç araç.</summary>
public partial class AracSecici : UserControl
{
    private class ModelKarti(Arac arac) : INotifyPropertyChanged
    {
        private ImageSource? _foto;
        private int _no;
        private ModelIlanlari? _ilanlar;

        public Arac Arac { get; } = arac;
        public string Marka => Arac.Marka.ToUpperInvariant();
        public string Bilgi => $"{Arac.Kasa} · {Arac.YakitMetni}";
        public string Kunye => Arac.FotografKunyesi == "" ? "Fotoğraf yok" : $"Foto: {Arac.FotografKunyesi}";
        public ImageSource? Foto => _foto ??= Arac.Resim == "" ? null : FotoYukle.Ac(Arac.ResimYolu, 420);
        public bool IlanVar => _ilanlar is not null;
        public string Kira => _ilanlar is null ? "Şu an ilanı yok" : $"₺ {_ilanlar.EnDusuk:N0} / gün · {_ilanlar.Sayi} ilan";

        /// <summary>Seçilenler içindeki sırası, seçili değilse 0.</summary>
        public int No { get => _no; set { if (_no != value) { _no = value; Bildir(nameof(No), nameof(Secili)); } } }
        public bool Secili => No > 0;

        public event PropertyChangedEventHandler? PropertyChanged;

        public void IlanlariYaz(ModelIlanlari? ilanlar)
        {
            _ilanlar = ilanlar;
            Bildir(nameof(IlanVar), nameof(Kira));
        }

        private void Bildir(params string[] adlar)
        {
            foreach (var ad in adlar) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(ad));
        }
    }

    private record Satir(ModelKarti[] Kartlar, int Sutun);

    /// <param name="Deger">Boşsa bütün markalar.</param>
    private record MarkaSatiri(string Ad, string Deger, int Sayi, ImageSource? Logo)
    {
        public bool LogoVar => Logo is not null;
    }

    private record TepsiYuvasi(int Sira, ModelKarti? Kart, bool Acik)
    {
        public int No => Sira + 1;
        public bool Dolu => Kart is not null;
        public bool Bos => Kart is null;
        public ImageSource? Foto => Kart?.Foto;
        public string Yazi => Kart?.Arac.TamAd ?? $"{No}. aracı seç";
    }

    private readonly List<ModelKarti> _kartlar = Uygulama.Araclar.Hepsi.Select(a => new ModelKarti(a)).ToList();
    private readonly ModelKarti?[] _yuvalar = new ModelKarti?[Uygulama.EnFazlaKarsilastirma];
    private List<ModelKarti> _gorunen = [];
    private int _acik, _sutun;
    private string _kasa = "";
    private bool _hazir;

    public event Action? Bitti;
    public event Action? Vazgecildi;

    public AracSecici()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        IlanlariYaz(Uygulama.ModelIlanlari);

        KasaEkle("Tümü", "");
        foreach (var kasa in Uygulama.Araclar.Hepsi.GroupBy(a => a.Kasa).OrderByDescending(g => g.Count())) KasaEkle(kasa.Key, kasa.Key);
        ((RadioButton)Kasalar.Children[0]).IsChecked = true;
        Markalar.ItemsSource = Uygulama.Araclar.Hepsi.GroupBy(a => a.Marka).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new MarkaSatiri(g.Key, g.Key, g.Count(), g.First().Logo == "" ? null : FotoYukle.Ac(g.First().LogoYolu, 60)))
            .Prepend(new MarkaSatiri("Tüm markalar", "", _kartlar.Count, null)).ToList();
        Markalar.SelectedIndex = 0;
        _hazir = true;
        Suz();
        TepsiyiCiz();
        Loaded += (_, _) => Ara.Focus();
    }

    /// <summary>Seçilen araçların numaraları, yuva sırasıyla.</summary>
    public List<int> Secilenler => _yuvalar.OfType<ModelKarti>().Select(k => k.Arac.Id).ToList();

    /// <param name="yuva">Seçilen ilk araç bu yuvaya gelir.</param>
    public void Baslat(IReadOnlyList<int> secili, int yuva)
    {
        for (var i = 0; i < _yuvalar.Length; i++) _yuvalar[i] = i < secili.Count ? _kartlar.FirstOrDefault(k => k.Arac.Id == secili[i]) : null;
        _acik = _yuvalar[yuva] is null ? IlkBos() : yuva;
        TepsiyiCiz();
        IlanlariOku();
    }

    // ---------- Liste ----------

    private async void IlanlariOku()
    {
        var db = Uygulama.Db;
        IReadOnlyDictionary<int, ModelIlanlari> ilanlar;
        try { ilanlar = await Task.Run(db.Ilanlar.ModelIlanlari).ConfigureAwait(false); }
        catch (KayitHatasi) { return; } // bağlantı yoksa son bilinen kiralar kalır
        await Dispatcher.InvokeAsync(() =>
        {
            IlanlariYaz(ilanlar);
            Suz();
        });
    }

    private void IlanlariYaz(IReadOnlyDictionary<int, ModelIlanlari> ilanlar)
    {
        foreach (var kart in _kartlar) kart.IlanlariYaz(ilanlar.GetValueOrDefault(kart.Arac.Id));
    }

    private void KasaEkle(string ad, string deger)
    {
        var dugme = new RadioButton { Content = ad, Style = (Style)FindResource("KucukCip") };
        dugme.Checked += (_, _) =>
        {
            _kasa = deger;
            Suz();
        };
        Kasalar.Children.Add(dugme);
    }

    /// <summary>İlanı olan modeller başta gelir.</summary>
    private void Suz()
    {
        if (!_hazir) return;
        var uyan = Uygulama.Araclar.Ara(new AracFiltre { Metin = Ara.Text, Marka = (Markalar.SelectedItem as MarkaSatiri)?.Deger ?? "", Kasalar = _kasa == "" ? [] : [_kasa] })
            .Select(a => a.Id).ToHashSet();
        _gorunen = _kartlar.Where(k => uyan.Contains(k.Arac.Id) && (IlanliOlanlar.IsChecked != true || k.IlanVar)).OrderByDescending(k => k.IlanVar).ToList();
        AraIpucu.Visibility = Ara.Text == "" ? Visibility.Visible : Visibility.Collapsed;
        Sayi.Text = $"{_gorunen.Count} model";
        SonucYok.Visibility = _gorunen.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Dizilsin();
        (Satirlar.Template.FindName("Kaydirma", Satirlar) as ScrollViewer)?.ScrollToTop();
    }

    private void Dizilsin()
    {
        _sutun = Math.Max(1, (int)((Satirlar.ActualWidth - 20) / 205));
        Satirlar.ItemsSource = _gorunen.Chunk(_sutun).Select(k => new Satir(k, _sutun)).ToList();
    }

    // ---------- Seçim ----------

    private int IlkBos() => Array.IndexOf(_yuvalar, null) is var bos and >= 0 ? bos : _yuvalar.Length - 1;

    /// <summary>Seçili araca basınca çıkar. Değilse açık yuvaya yazılır ve sıradaki boş yuvaya geçilir.</summary>
    private void Sec(ModelKarti kart)
    {
        if (kart.Secili) Bosalt(Array.IndexOf(_yuvalar, kart));
        else
        {
            _yuvalar[_acik] = kart;
            if (_yuvalar.Contains(null)) _acik = IlkBos();
            TepsiyiCiz();
        }
    }

    private void Bosalt(int sira)
    {
        _yuvalar[sira] = null;
        _acik = sira;
        TepsiyiCiz();
    }

    private void TepsiyiCiz()
    {
        foreach (var kart in _kartlar) kart.No = Array.IndexOf(_yuvalar, kart) + 1;
        Tepsi.ItemsSource = _yuvalar.Select((k, i) => new TepsiYuvasi(i, k, i == _acik)).ToList();
        var sayi = Secilenler.Count;
        Tamam.Content = sayi < 2 ? "Tamam" : $"Karşılaştır ({sayi})";
    }

    // ---------- Olaylar ----------

    private void Model_Click(object gonderen, RoutedEventArgs e) => Sec((ModelKarti)((FrameworkElement)gonderen).DataContext);

    private void Yuva_Click(object gonderen, RoutedEventArgs e)
    {
        _acik = ((TepsiYuvasi)((FrameworkElement)gonderen).DataContext).Sira;
        TepsiyiCiz();
    }

    private void YuvaBosalt_Click(object gonderen, RoutedEventArgs e)
    {
        e.Handled = true; // yuvanın kendi düğmesi de tetiklenmesin
        Bosalt(((TepsiYuvasi)((FrameworkElement)gonderen).DataContext).Sira);
    }

    private void Ara_TextChanged(object gonderen, TextChangedEventArgs e) => Suz();

    /// <summary>Enter listedeki ilk aracı seçer.</summary>
    private void Ara_KeyDown(object gonderen, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (Ara.Text == "" || _gorunen.FirstOrDefault(k => !k.Secili) is not { } ilk) return;
        Sec(ilk);
        Ara.SelectAll();
    }

    private void Markalar_SelectionChanged(object gonderen, SelectionChangedEventArgs e) => Suz();
    private void Suzgec_Degisti(object gonderen, RoutedEventArgs e) => Suz();

    private void Satirlar_SizeChanged(object gonderen, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && Math.Max(1, (int)((Satirlar.ActualWidth - 20) / 205)) != _sutun) Dizilsin();
    }

    private void Temizle_Click(object gonderen, RoutedEventArgs e)
    {
        _hazir = false;
        Ara.Text = "";
        IlanliOlanlar.IsChecked = false;
        Markalar.SelectedIndex = 0;
        ((RadioButton)Kasalar.Children[0]).IsChecked = true;
        _hazir = true;
        Suz();
    }

    private void Tamam_Click(object gonderen, RoutedEventArgs e) => Bitti?.Invoke();
    private void Vazgec_Click(object gonderen, RoutedEventArgs e) => Vazgecildi?.Invoke();
}
