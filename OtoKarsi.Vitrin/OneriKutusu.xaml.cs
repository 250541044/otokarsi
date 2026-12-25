using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Bütçe ve ihtiyaca göre yapay zekâdan araç önerisi alınan kutu.</summary>
public partial class OneriKutusu : UserControl
{
    private record OneriKarti(Aday Aday, string Ad, string Fiyat, string Neden, string Baglanti, ImageSource? Foto);

    private const string SehirYok = "Fark etmez", DugmeYazisi = "Araç öner";
    private static readonly string[] Turler = ["Satılık araç", "Kiralık araç"]; // sırası IlanTuru ile aynı

    private int _istekNo; // yeni istek ya da temizleme, yoldaki eski cevabı geçersiz kılar

    public event Action<Ilan>? IlanIstendi;
    public event Action<Arac>? ModelIstendi;

    public OneriKutusu()
    {
        InitializeComponent();
        Tur.ItemsSource = Turler;
        Tur.SelectedIndex = 0;
        Sehir.ItemsSource = new[] { SehirYok }.Concat(Iller.Hepsi).ToList();
        Sehir.SelectedIndex = 0;
        OneriAl.Content = DugmeYazisi;
    }

    /// <summary>Eski öneriyi kaldırır: araçlar ya da veritabanı değişince ilanlar artık geçerli olmayabilir.</summary>
    public void Temizle()
    {
        _istekNo++;
        Mesaj.Visibility = Sonuc.Visibility = Visibility.Collapsed;
        BekleniyorGoster(false);
    }

    private OneriIstegi Istek => new(Ihtiyac.Text.Trim(), Rakamlar(Butce.Text) is { Length: > 0 } r ? decimal.Parse(r) : null,
        (IlanTuru)Tur.SelectedIndex, Sehir.SelectedIndex <= 0 ? null : (string)Sehir.SelectedItem);

    private async void OneriAl_Click(object gonderen, RoutedEventArgs e) => await Oner();

    private async Task Oner()
    {
        if (!OneriAl.IsEnabled) return;
        var istek = Istek;
        if (istek.Ihtiyac == "" && istek.Butce is null)
        {
            MesajYaz("Bütçeni ya da aracı nasıl kullanacağını yaz.");
            return;
        }
        var no = ++_istekNo;
        Sonuc.Visibility = Visibility.Collapsed;
        MesajYaz("İlanlara bakıyorum, birkaç saniye sürebilir...");
        BekleniyorGoster(true);
        OneriSonucu? sonuc = null;
        string mesaj;
        try
        {
            var (db, araclar, onerici) = (Uygulama.Db, Uygulama.Araclar, Uygulama.Onerici);
            var adaylar = await Task.Run(() => AdaySecici.Sec(istek, db.Ilanlar.Yayindakiler(), araclar)).ConfigureAwait(false);
            if (adaylar.Count > 0) sonuc = await onerici.Oner(istek, adaylar).ConfigureAwait(false);
            mesaj = sonuc is not null ? "" : UygunYok(istek);
        }
        catch (KayitHatasi hata) { mesaj = hata.Message; } // yapay zekâ ya da veritabanı bağlantısı
        await Dispatcher.InvokeAsync(() =>
        {
            if (no != _istekNo) return;
            BekleniyorGoster(false);
            MesajYaz(mesaj);
            if (sonuc is not null) SonucuGoster(sonuc);
        });
    }

    private static string UygunYok(OneriIstegi istek) => (istek.Tur, istek.Butce) switch
    {
        (IlanTuru.Kiralik, null) => "Şu an yayında kiralık ilan yok.",
        (IlanTuru.Kiralik, { } b) => $"Günlüğü ₺ {b:N0} ya da altında kiralık ilan yok. Bütçeni artırmayı dene.",
        (_, { } b) => $"₺ {b:N0} ya da altında araç yok. Bütçeni artırmayı dene.",
        _ => "Önerilecek araç yok."
    };

    private void SonucuGoster(OneriSonucu sonuc)
    {
        Ozet.Text = sonuc.Ozet;
        Araclar.ItemsSource = sonuc.Araclar.Select(o =>
        {
            var (a, ilan) = (o.Aday.Arac, o.Aday.Ilan);
            return ilan is null
                ? new OneriKarti(o.Aday, a.TamAd, $"₺ {a.Fiyat:N0} · örnek fiyat, ilanı yok", o.Neden, "Katalogda gör →", FotoYukle.Ac(a.ResimYolu, 240))
                : new OneriKarti(o.Aday, $"{a.TamAd} · {ilan.Yil}", $"{ilan.FiyatMetni} · {ilan.Kurum?.Unvan}, {ilan.Sehir}", o.Neden, "İlanı aç →", FotoYukle.Ac(a.ResimYolu, 240));
        }).ToList();
        Sonuc.Visibility = Visibility.Visible;
    }

    private void BekleniyorGoster(bool bekleniyor)
    {
        OneriAl.IsEnabled = !bekleniyor;
        OneriAl.Opacity = bekleniyor ? .55 : 1;
        OneriAl.Content = bekleniyor ? "Düşünüyor..." : DugmeYazisi;
    }

    private void MesajYaz(string mesaj)
    {
        Mesaj.Text = mesaj;
        Mesaj.Visibility = mesaj == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Arac_Click(object gonderen, RoutedEventArgs e)
    {
        var aday = ((OneriKarti)((FrameworkElement)gonderen).DataContext).Aday;
        if (aday.Ilan is { } ilan) IlanIstendi?.Invoke(ilan);
        else ModelIstendi?.Invoke(aday.Arac);
    }

    private void Tur_SelectionChanged(object gonderen, SelectionChangedEventArgs e) =>
        ButceEtiketi.Text = Tur.SelectedIndex == (int)IlanTuru.Kiralik ? "Günlük bütçen (₺)" : "Bütçen (₺)";

    private static string Rakamlar(string metin) => string.Concat(metin.Where(char.IsAsciiDigit)).TrimStart('0');

    /// <summary>Yazarken binlik ayırır: 1500000 → 1.500.000</summary>
    private void Butce_TextChanged(object gonderen, TextChangedEventArgs e)
    {
        var duzgun = Rakamlar(Butce.Text) is { Length: > 0 } r ? $"{decimal.Parse(r):N0}" : "";
        if (duzgun == Butce.Text) return;
        var sagda = Butce.Text.Length - Butce.CaretIndex; // imleç, sağındaki rakamlara göre yerinde kalır
        Butce.Text = duzgun;
        Butce.CaretIndex = Math.Max(0, duzgun.Length - sagda);
    }

    private async void Kutu_KeyDown(object gonderen, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        await Oner();
    }
}
