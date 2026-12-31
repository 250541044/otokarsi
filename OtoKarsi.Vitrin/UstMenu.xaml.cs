using System.Windows;
using System.Windows.Controls;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

public enum Sayfa { Ana, Arama, Ilanlar, Markalar, Karsilastirma, Turkiye, RentACar, Yonetim, Panel }

public partial class UstMenu : UserControl
{
    public event Action<Sayfa>? SayfaSecildi;
    public event Action<bool>? TemaSecildi;
    /// <summary>True: İngilizce.</summary>
    public event Action<bool>? DilSecildi;
    public event Action? GirisTiklandi;
    public event Action? SifreTiklandi;
    public event Action? BaglantiIstendi;
    public event Action? MesajlarIstendi;

    /// <summary>Bu bilgisayar ortak veritabanına bağlanacak biçimde ayarlı mı?</summary>
    public Func<bool> OrtakBekleniyor { get; set; } = () => false;

    /// <summary>Ortak veritabanına şu an bağlanılıyor mu?</summary>
    public Func<bool> Baglaniyor { get; set; } = () => false;

    public UstMenu()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Sigdir();
        VitrinTema.Bagla(this);
    }

    /// <summary>Açık sayfayı, karşılaştırma sayısını, temayı ve giriş durumunu menüye yansıtır.</summary>
    public void Yenile(Sayfa acik)
    {
        Arama.IsChecked = acik == Sayfa.Arama;
        Ilanlar.IsChecked = acik == Sayfa.Ilanlar;
        Markalar.IsChecked = acik == Sayfa.Markalar;
        Karsilastirma.IsChecked = acik == Sayfa.Karsilastirma;
        Turkiye.IsChecked = acik == Sayfa.Turkiye;
        RentACar.IsChecked = acik == Sayfa.RentACar;
        Yonetim.IsChecked = acik == Sayfa.Yonetim;
        Panel.IsChecked = acik == Sayfa.Panel;
        PaneliYaz();
        var sayi = Uygulama.Karsilastirma.Count;
        Karsilastirma.Content = sayi == 0 ? "Karşılaştır" : $"Karşılaştır ({sayi})";
        Gece.IsChecked = Renkler.Gece;
        Gunduz.IsChecked = !Renkler.Gece;
        Ingilizce.IsChecked = Dil.Ingilizce;
        Turkce.IsChecked = !Dil.Ingilizce;
        Giris.Content = Uygulama.Hesap is null ? "Giriş yap" : "Çıkış yap";
        HesapAdi.Text = Uygulama.Hesap?.GorunenAd ?? "";
        Cevrimdisi.Visibility = !Uygulama.Db.Ortak && OrtakBekleniyor() ? Visibility.Visible : Visibility.Collapsed;
        // Kullanıcı ve kurum hesapları yönetim sayfasını görmez
        Yonetim.Visibility = Uygulama.Hesap is null or { AraclariYonetebilir: true } ? Visibility.Visible : Visibility.Collapsed;
        Sigdir();
    }

    /// <summary>Bekleyen talep, yeni cevap ve okunmamış mesaj sayısı.</summary>
    public int Bildirim { get; set { field = value; PaneliYaz(); } }

    /// <summary>Sohbet simgesindeki sayı.</summary>
    public int OkunmamisMesaj
    {
        get;
        set
        {
            field = value;
            MesajSayisi.Visibility = value > 0 ? Visibility.Visible : Visibility.Collapsed;
            MesajSayisiYazisi.Text = value > 9 ? "9+" : value.ToString();
        }
    }

    private void PaneliYaz()
    {
        var ad = Uygulama.Hesap is KurumHesabi ? "Panelim" : "Hesabım";
        Panel.Content = Bildirim == 0 ? ad : $"{ad} ({Bildirim})";
        Panel.Visibility = Mesajlar.Visibility = Uygulama.Hesap is KurumHesabi or KullaniciHesabi ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Logo_Click(object gonderen, RoutedEventArgs e) => SayfaSecildi?.Invoke(Sayfa.Ana);
    private void Sayfa_Click(object gonderen, RoutedEventArgs e) => SayfaSecildi?.Invoke(Enum.Parse<Sayfa>(((RadioButton)gonderen).Name));
    private void Tema_Click(object gonderen, RoutedEventArgs e) => TemaSecildi?.Invoke(gonderen == Gece);
    private void Dil_Click(object gonderen, RoutedEventArgs e) => DilSecildi?.Invoke(gonderen == Ingilizce);
    private void Mesajlar_Click(object gonderen, RoutedEventArgs e) => MesajlarIstendi?.Invoke();
    private void Cevrimdisi_Click(object gonderen, RoutedEventArgs e) => BaglantiIstendi?.Invoke();
    private void Sifre_Click(object gonderen, RoutedEventArgs e) => SifreTiklandi?.Invoke();
    private void Giris_Click(object gonderen, RoutedEventArgs e) => GirisTiklandi?.Invoke();

    /// <summary>Dar pencerede aralıklar daralır, yoksa gece ve gündüz düğmesi sıkışır.</summary>
    private void Sigdir()
    {
        var dar = ActualWidth < 1280;
        Logo.Margin = new Thickness(0, 0, dar ? 16 : 40, 0);
        foreach (var dugme in new[] { Arama, Ilanlar, Markalar, Karsilastirma, Turkiye, RentACar, Yonetim, Panel }) dugme.Margin = new Thickness(0, 0, dar ? 10 : 30, 0);
        Tema.Margin = new Thickness(0, 0, dar ? 14 : 28, 0);
        DilSecimi.Margin = new Thickness(0, 0, dar ? 8 : 14, 0);
        HesapDugmesi.Margin = Cevrimdisi.Margin = Mesajlar.Margin = new Thickness(0, 0, dar ? 12 : 18, 0);
        HesapAdi.MaxWidth = dar ? 90 : 180;
        foreach (var secim in new[] { Gunduz, Gece, Turkce, Ingilizce }) secim.Visibility = dar && secim.IsChecked == true ? Visibility.Collapsed : Visibility.Visible; // darda yalnızca geçilecek seçenek görünür
        // Darda "Çevrimdışı" yazısı hesap adının yerini alır, ikisi birden sığmaz
        HesapDugmesi.Visibility = Uygulama.Hesap is null || (dar && Cevrimdisi.Visibility == Visibility.Visible) ? Visibility.Collapsed : Visibility.Visible;
        CevrimdisiYazisi.Text = Baglaniyor() ? "Bağlanıyor…" : dar ? "Çevrimdışı" : "Çevrimdışı · yeniden dene";
    }
}
