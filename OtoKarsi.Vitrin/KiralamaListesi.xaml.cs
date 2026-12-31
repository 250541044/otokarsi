using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Haritanın yanındaki yer listesi. Seçilen yerin telefonu, saatleri ve düğmeleri açılır.</summary>
public partial class KiralamaListesi : UserControl
{
    public event Action<KiralamaYeri?>? Secildi;
    public event Action<KiralamaYeri>? YolIstendi;
    public event Action<KiralamaYeri>? SiteIstendi;
    public event Action<KiralamaYeri>? IlanlarIstendi;
    public event Action<KiralamaYeri>? MesajIstendi;
    public event Action<YerTuru>? TurSecildi;

    public KiralamaListesi()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
    }

    /// <param name="bosYazisi">Liste boşsa görünecek yazı.</param>
    public void Goster(IReadOnlyList<KiralamaYeri> yerler, string bosYazisi)
    {
        Liste.ItemsSource = yerler;
        Bos.Text = bosYazisi;
        Bos.Visibility = yerler.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (yerler.Count > 0) Liste.ScrollIntoView(yerler[0]);
    }

    public void Sec(KiralamaYeri? yer)
    {
        Liste.SelectedItem = yer;
        if (yer is not null) Liste.ScrollIntoView(yer);
    }

    private void Tur_Click(object gonderen, RoutedEventArgs e) => TurSecildi?.Invoke(gonderen == SarjTuru ? YerTuru.Sarj : YerTuru.Kiralama);

    public void TuruIsaretle(YerTuru tur) => (tur == YerTuru.Sarj ? SarjTuru : KiralamaTuru).IsChecked = true;

    private void Liste_SelectionChanged(object gonderen, SelectionChangedEventArgs e) => Secildi?.Invoke(Liste.SelectedItem as KiralamaYeri);

    private void Dugme_Click(object gonderen, RoutedEventArgs e)
    {
        var dugme = (Button)gonderen;
        if (dugme.DataContext is not KiralamaYeri yer) return;
        (dugme.Tag switch { "yol" => YolIstendi, "site" => SiteIstendi, "mesaj" => MesajIstendi, _ => IlanlarIstendi })?.Invoke(yer);
    }
}

/// <summary>Bilgi yoksa ona bağlı düğme görünmez.</summary>
public class VarsaGorunur : IValueConverter
{
    public object Convert(object? deger, Type tur, object? ek, CultureInfo dil) => deger is null ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object deger, Type tur, object? ek, CultureInfo dil) => throw new NotSupportedException();
}
