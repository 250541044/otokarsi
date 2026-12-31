using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Müşteri ile kurumun yazıştığı sayfa. Solda konuşmalar, sağda seçilen konuşma.</summary>
public partial class MesajSayfasi : UserControl
{
    private record Kisi(int Id, string Ad, string Son, int Okunmamis)
    {
        public bool Yeni => Okunmamis > 0;
    }

    private record Satir(string Konu, string Metin, string Zaman, bool Benim);

    private int _karsi;
    private bool _dolduruluyor;

    /// <summary>Mesaj okununca ya da gönderilince menüdeki sayı yenilensin.</summary>
    public event Action? Degisti;

    public MesajSayfasi()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
    }

    /// <param name="karsiId">Verilirse o konuşma açılır. Daha önce yazışılmamışsa boş konuşma başlar.</param>
    public void Yenile(int? karsiId = null)
    {
        if (Uygulama.Hesap is not { } hesap) return;
        if (karsiId is { } id) _karsi = id;
        var kisiler = Uygulama.Db.Mesajlar.Konusmalar(hesap).Select(k => new Kisi(k.KarsiId, k.KarsiAdi, k.SonMesaj, k.Okunmamis)).ToList();
        if (karsiId is not null && kisiler.All(k => k.Id != _karsi) && Uygulama.Db.Hesaplar.Getir(_karsi) is { } yeni)
            kisiler.Insert(0, new Kisi(yeni.Id, yeni.GorunenAd, "", 0));
        _dolduruluyor = true;
        Kisiler.ItemsSource = kisiler;
        Kisiler.SelectedItem = kisiler.FirstOrDefault(k => k.Id == _karsi) ?? kisiler.FirstOrDefault();
        _dolduruluyor = false;
        Icerik.Visibility = kisiler.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Bos.Text = kisiler.Count > 0 ? "" : hesap is KurumHesabi ? "Henüz mesaj yok. Müşteriler ilanlarından sana yazınca burada görünür." : "Henüz mesajın yok. Bir ilanı açıp \"Mesaj yaz\" düğmesine basarak kuruma soru sorabilirsin.";
        KonusmayiAc();
    }

    private void KonusmayiAc()
    {
        if (Kisiler.SelectedItem is not Kisi kisi || Uygulama.Hesap is not { } hesap) return;
        _karsi = kisi.Id;
        Kiminle.Text = kisi.Ad;
        Uyari.Text = "";
        var kurum = hesap is KurumHesabi;
        Satirlar.ItemsSource = Uygulama.Db.Mesajlar.Ac(hesap, kisi.Id).Select(m => new Satir(m.Konu, m.Metin, m.Tarih.ToLocalTime().ToString("d MMMM HH:mm"), m.KurumYazdi == kurum)).ToList();
        Kaydirma.UpdateLayout();
        Kaydirma.ScrollToEnd();
        if (!kisi.Yeni) return;
        // Açılan konuşma okunmuş sayılır, yanındaki sayı silinir
        _dolduruluyor = true;
        var liste = ((IEnumerable<Kisi>)Kisiler.ItemsSource).Select(k => k == kisi ? k with { Okunmamis = 0 } : k).ToList();
        Kisiler.ItemsSource = liste;
        Kisiler.SelectedItem = liste.First(k => k.Id == kisi.Id);
        _dolduruluyor = false;
        Degisti?.Invoke();
    }

    private void Kisiler_SelectionChanged(object gonderen, SelectionChangedEventArgs e)
    {
        if (!_dolduruluyor && Kisiler.SelectedItem is Kisi kisi) KonusmayiAc();
    }

    private void Gonder_Click(object gonderen, RoutedEventArgs e) => MesajGonder();

    /// <summary>Enter gönderir, Shift+Enter alt satıra geçer.</summary>
    private void Metin_KeyDown(object gonderen, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (Keyboard.Modifiers == ModifierKeys.Shift) Metin.SelectedText = "\n";
        else MesajGonder();
        Metin.CaretIndex += Metin.SelectionLength;
    }

    private void MesajGonder()
    {
        if (Uygulama.Hesap is not { } hesap || _karsi == 0) return;
        try
        {
            Uygulama.Db.Mesajlar.Gonder(hesap, _karsi, Metin.Text);
            Metin.Text = "";
            Yenile(_karsi);
        }
        catch (KayitHatasi hata) { Uyari.Text = hata.Message; }
    }
}
