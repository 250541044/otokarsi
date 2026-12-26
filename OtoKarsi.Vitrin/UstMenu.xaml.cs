using System.Windows;
using System.Windows.Controls;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

public enum Sayfa { Ana, Arama, Ilanlar, Markalar, Karsilastirma, Turkiye, Yonetim }

public partial class UstMenu : UserControl
{
    public event Action<Sayfa>? SayfaSecildi;
    public event Action<bool>? TemaSecildi;
    public event Action? GirisTiklandi;
    public event Action? SifreTiklandi;
    public event Action? BaglantiIstendi;

    /// <summary>Bu bilgisayar ortak veritabanına bağlanacak biçimde ayarlı mı?</summary>
    public Func<bool> OrtakBekleniyor { get; set; } = () => false;

    public UstMenu()
    {
        InitializeComponent();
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
        Yonetim.IsChecked = acik == Sayfa.Yonetim;
        var sayi = Uygulama.Karsilastirma.Count;
        Karsilastirma.Content = sayi == 0 ? "Karşılaştır" : $"Karşılaştır ({sayi})";
        Gece.IsChecked = Renkler.Gece;
        Gunduz.IsChecked = !Renkler.Gece;
        Giris.Content = Uygulama.Hesap is null ? "Giriş yap" : "Çıkış yap";
        HesapAdi.Text = Uygulama.Hesap?.GorunenAd ?? "";
        HesapDugmesi.Visibility = Uygulama.Hesap is null ? Visibility.Collapsed : Visibility.Visible;
        Cevrimdisi.Visibility = !Uygulama.Db.Ortak && OrtakBekleniyor() ? Visibility.Visible : Visibility.Collapsed;
        // Kullanıcı ve kurum hesapları yönetim sayfasını görmez
        Yonetim.Visibility = Uygulama.Hesap is null or { AraclariYonetebilir: true } ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Logo_Click(object gonderen, RoutedEventArgs e) => SayfaSecildi?.Invoke(Sayfa.Ana);
    private void Sayfa_Click(object gonderen, RoutedEventArgs e) => SayfaSecildi?.Invoke(Enum.Parse<Sayfa>(((RadioButton)gonderen).Name));
    private void Tema_Click(object gonderen, RoutedEventArgs e) => TemaSecildi?.Invoke(gonderen == Gece);
    private void Cevrimdisi_Click(object gonderen, RoutedEventArgs e) => BaglantiIstendi?.Invoke();
    private void Sifre_Click(object gonderen, RoutedEventArgs e) => SifreTiklandi?.Invoke();
    private void Giris_Click(object gonderen, RoutedEventArgs e) => GirisTiklandi?.Invoke();
}
