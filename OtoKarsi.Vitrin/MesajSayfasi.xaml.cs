using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using OtoKarsi.Veri;

namespace OtoKarsi.Vitrin;

/// <summary>Müşteri ile rent a car'ın sohbeti: solda konuşmalar, sağda seçilen konuşma. Açıkken yeni mesajlar kendiliğinden gelir.</summary>
public partial class MesajSayfasi : UserControl
{
    private record Kisi(int Id, string Ad, string Son, string Zaman, int Okunmamis, bool SonuBenim)
    {
        public bool Yeni => Okunmamis > 0;
        public string Harfler => BasHarfler(Ad);
    }

    /// <summary>Konuşulan aracın kartı. İlan silinmişse yalnızca adı kalır.</summary>
    private record KonuKarti(string Ad, string Bilgi, ImageSource? Foto, Ilan? Ilan)
    {
        public bool FotoVar => Foto is not null;
    }

    /// <param name="Gun">O günün ilk mesajıysa tarih, değilse boş.</param>
    /// <param name="Acilir">Araç kartına basınca ilan açılır.</param>
    private record Satir(string Gun, KonuKarti? Konu, string Metin, string Saat, bool Benim, string Tik, bool Acilir);

    /// <summary>Ekranda gösterilen her şey. Uzaktaki veritabanından arka planda okunur.</summary>
    private record Durum(List<Konusma> Konusmalar, Hesap? Karsi, KurumPuani? Puan, List<Mesaj> Mesajlar, Talep? Talep, Dictionary<int, Ilan?> Ilanlar);

    private static readonly string[] MusteriSorulari =
        ["Araç bu tarihlerde müsait mi?", "Depozitoyu nasıl ödüyorum?", "Aracı havalimanında teslim alabilir miyim?", "Günlük kilometre sınırı var mı?", "Bebek koltuğu var mı?"];
    private static readonly string[] KurumCevaplari =
        ["Merhaba, nasıl yardımcı olabilirim?", "Araç bu tarihlerde müsait, ilandan talep gönderebilirsin.", "Depozito araç dönünce iade edilir.", "Gelirken ehliyetini ve kimliğini getir.", "Araç hazır, seni bekliyoruz."];

    private readonly DispatcherTimer _saat = new() { Interval = TimeSpan.FromSeconds(4) };
    /// <summary>Rent a car'ın yüklediği ilan fotoğrafları; her yenilemede yeniden indirilmesin.</summary>
    private readonly ConcurrentDictionary<(int Ilan, int No), ImageSource?> _fotolar = new();
    private List<Kisi> _kisiler = [];
    private int _karsi, _okumaNo;
    private bool _dolduruluyor, _okunuyor, _tek;
    private string _gorunen = "";
    private Ilan? _yeniKonu;
    private Konum? _konum;

    /// <summary>Mesaj okununca ya da gönderilince menüdeki sayı yenilensin.</summary>
    public event Action? Degisti;
    public event Action<Ilan>? IlanIstendi;
    public event Action? TalepIstendi;

    /// <summary>Pencere küçültülmüşse mesajlar okundu sayılmaz.</summary>
    public Func<bool> Bakiliyor { get; set; } = () => true;

    public MesajSayfasi()
    {
        InitializeComponent();
        VitrinTema.Bagla(this);
        Metin.MaxLength = Mesaj.EnUzun;
        _saat.Tick += (_, _) => { if (!_okunuyor && Bakiliyor()) Oku(false); };
        IsVisibleChanged += (_, _) => { if (IsVisible) _saat.Start(); else _saat.Stop(); };
        Unloaded += (_, _) => _saat.Stop();
    }

    /// <summary>Soldaki liste olmadan yalnızca bu kurumla konuşma açılır.</summary>
    /// <param name="konu">Verilirse ilk mesaja bu aracın kartı eklenir.</param>
    public void TekKonusma(int kurumId, Ilan? konu)
    {
        _tek = true;
        ListeSutunu.Width = new GridLength(0);
        ListeKutusu.Visibility = Visibility.Collapsed;
        Kok.Margin = new Thickness(14);
        Yenile(kurumId, konu);
    }

    /// <param name="karsiId">Verilirse o konuşma açılır. Daha önce yazışılmamışsa boş konuşma başlar.</param>
    public void Yenile(int? karsiId = null, Ilan? konu = null)
    {
        if (karsiId is { } id && id != _karsi)
        {
            _karsi = id;
            Metin.Text = "";
            _yeniKonu = null;
        }
        if (konu is not null) _yeniKonu = konu;
        UyariYaz("");
        Oku(true);
    }

    // ---------- Okuma ----------

    /// <param name="hepsi">Değilse yalnızca bir şey değiştiyse ekran yenilenir.</param>
    private async void Oku(bool hepsi)
    {
        if (Uygulama.Hesap is not (KullaniciHesabi or KurumHesabi) || Uygulama.Hesap is not { } hesap) return;
        var (no, db, karsi, yeniKonu) = (++_okumaNo, Uygulama.Db, _karsi, _yeniKonu);
        _okunuyor = true;
        Durum? durum = null;
        var hata = "";
        try { durum = await Task.Run(() => Oku(db, hesap, karsi, yeniKonu)).ConfigureAwait(false); }
        catch (KayitHatasi h) { hata = h.Message; }
        await Dispatcher.InvokeAsync(() =>
        {
            if (no != _okumaNo) return;
            _okunuyor = false;
            if (Uygulama.Hesap?.Id != hesap.Id) return;
            if (durum is null) UyariYaz(hata);
            else if (hepsi || Imza(durum) != _gorunen) Ciz(durum, hesap);
        });
    }

    private Durum Oku(Veritabani db, Hesap hesap, int karsi, Ilan? yeniKonu)
    {
        if (karsi == 0) karsi = db.Mesajlar.Konusmalar(hesap).FirstOrDefault()?.KarsiId ?? 0;
        var mesajlar = karsi == 0 ? [] : db.Mesajlar.Ac(hesap, karsi); // önce okunur ki listedeki sayı da düşsün
        var ilanlar = mesajlar.Select(m => m.IlanId).OfType<int>().Distinct().ToDictionary(i => i, db.Ilanlar.Getir);
        foreach (var ilan in ilanlar.Values.Append(yeniKonu).OfType<Ilan>().Where(i => i.FotografNo > 0))
            _fotolar.GetOrAdd((ilan.Id, ilan.FotografNo), _ => db.Ilanlar.Fotograf(ilan.Id) is { } veri ? FotoYukle.Ac(veri, 200) : null);
        var kurum = hesap is KurumHesabi;
        var kisi = karsi == 0 ? null : db.Hesaplar.Getir(karsi);
        return new Durum(_tek ? [] : db.Mesajlar.Konusmalar(hesap), kisi, kisi is KurumHesabi ? db.Talepler.Puan(karsi) : null, mesajlar,
            karsi == 0 ? null : kurum ? db.Talepler.Suren(karsi, hesap.Id) : db.Talepler.Suren(hesap.Id, karsi), ilanlar);
    }

    private static string Imza(Durum d) => string.Join("|", d.Konusmalar.Select(k => $"{k.KarsiId},{k.Tarih.Ticks},{k.Okunmamis}")) + "#"
        + d.Karsi?.Id + "#" + d.Mesajlar.Count + "," + d.Mesajlar.Count(m => m.Okundu) + "#" + d.Talep?.Id + d.Talep?.DurumAdi;

    // ---------- Gösterme ----------

    private void Ciz(Durum d, Hesap hesap)
    {
        var yeniMesaj = d.Mesajlar.Count != Satirlar.Items.Count || d.Karsi?.Id != _karsi || !_gorunen.Contains($"#{d.Karsi?.Id}#");
        var altta = Kaydirma.VerticalOffset >= Kaydirma.ScrollableHeight - 60;
        _gorunen = Imza(d);
        _karsi = d.Karsi?.Id ?? 0;
        _kisiler = d.Konusmalar.Select(k => new Kisi(k.KarsiId, k.KarsiAdi, k.SonMesaj, Zaman(k.Tarih.ToLocalTime()), k.Okunmamis, k.SonuBenim)).ToList();
        if (d.Karsi is { } yeni && _kisiler.All(k => k.Id != yeni.Id)) _kisiler.Insert(0, new Kisi(yeni.Id, yeni.GorunenAd, "", "", 0, false));
        KisileriSuz();

        Icerik.Visibility = d.Karsi is not null ? Visibility.Visible : Visibility.Collapsed;
        Bos.Text = d.Karsi is not null ? "" : hesap is KurumHesabi ? "Henüz mesaj yok. Müşteriler ilanlarından sana yazınca burada görünür."
            : "Henüz mesajın yok. Bir ilanı açıp \"Mesaj yaz\" düğmesine basarak rent a car'a soru sorabilirsin.";
        if (d.Karsi is null) return;
        KarsiyiYaz(d);
        TalebiYaz(d.Talep);

        var kurumYazar = hesap is KurumHesabi;
        var kartlar = d.Ilanlar.Where(i => i.Value is not null).ToDictionary(i => i.Key, i => KartYap(i.Value!));
        DateTime? gun = null;
        Satirlar.ItemsSource = d.Mesajlar.Select(m =>
        {
            var tarih = m.Tarih.ToLocalTime();
            var yeniGun = tarih.Date != gun;
            gun = tarih.Date;
            var konu = m.IlanId is { } i && kartlar.TryGetValue(i, out var kart) ? kart : m.Konu == "" ? null : new KonuKarti(m.Konu, m.IlanId is null ? "" : "Bu ilan artık yok", null, null);
            return new Satir(yeniGun ? GunAdi(tarih) : "", konu, m.Metin, tarih.ToString("HH:mm", CultureInfo.InvariantCulture), m.KurumYazdi == kurumYazar, m.Okundu ? "✓✓ Görüldü" : "✓",
                konu?.Ilan is not null && IlanIstendi is not null);
        }).ToList();

        if (_yeniKonu is not null && d.Mesajlar.LastOrDefault(m => m.IlanId is not null)?.IlanId == _yeniKonu.Id) _yeniKonu = null; // zaten bu araç konuşuluyor
        KonuyuYaz();
        Hazir.ItemsSource = kurumYazar ? KurumCevaplari : MusteriSorulari;
        IlkMesaj.Visibility = d.Mesajlar.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        IlkMesajYazisi.Text = "Merak ettiğini sor ya da aşağıdaki hazır sorulardan birine bas. Cevap gelince burada ve menüde görürsün.";
        if (yeniMesaj || altta)
        {
            Kaydirma.UpdateLayout();
            Kaydirma.ScrollToEnd();
        }
        Degisti?.Invoke();
    }

    private void KarsiyiYaz(Durum d)
    {
        Kiminle.Text = d.Karsi!.GorunenAd;
        KarsiHarfler.Text = BasHarfler(d.Karsi.GorunenAd);
        KarsiPuan.Text = d.Puan?.Metin ?? "";
        var kurum = d.Karsi as KurumHesabi;
        KarsiBilgi.Text = kurum is null ? string.Join(" · ", new[] { "Müşteri", d.Talep?.Telefon ?? "" }.Where(b => b != ""))
            : string.Join(" · ", new[] { "Rent a car", kurum.Sehir, kurum.Telefon, kurum.CalismaSaatleri }.Where(b => b != ""));
        _konum = kurum?.Konum;
        YolTarifi.Visibility = _konum is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void TalebiYaz(Talep? talep)
    {
        TalepSeridi.Visibility = talep is null ? Visibility.Collapsed : Visibility.Visible;
        if (talep is null) return;
        TalepBilgisi.Text = $"{talep.Baslik} · {talep.TarihAraligi} · {talep.TutarMetni}";
        TalepDurumu.Text = talep.DurumAdi;
        TalepDurumu.SetResourceReference(TextBlock.ForegroundProperty, talep.Gecikti ? "Uyari" : talep.Kirada ? "Kirada" : "VurguYazi");
        TalebeGit.Visibility = TalepIstendi is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void KonuyuYaz()
    {
        KonuAlani.Visibility = _yeniKonu is null ? Visibility.Collapsed : Visibility.Visible;
        YeniKonu.Content = _yeniKonu is null ? null : KartYap(_yeniKonu);
    }

    private KonuKarti KartYap(Ilan ilan)
    {
        var arac = Uygulama.Araclar.Bul(ilan.AracId);
        var foto = _fotolar.GetValueOrDefault((ilan.Id, ilan.FotografNo)) ?? (arac is null || arac.Resim == "" ? null : FotoYukle.Ac(arac.ResimYolu, 200));
        return new KonuKarti($"{arac?.TamAd} · {ilan.Yil}", $"{ilan.FiyatMetni} · {ilan.DurumAdi}", foto, ilan);
    }

    private void KisileriSuz()
    {
        var aranan = AracDeposu.Sadelestir(Ara.Text);
        var uyan = _kisiler.Where(k => aranan == "" || AracDeposu.Sadelestir($"{k.Ad} {k.Son}").Contains(aranan)).ToList();
        _dolduruluyor = true;
        Kisiler.ItemsSource = uyan;
        Kisiler.SelectedItem = uyan.FirstOrDefault(k => k.Id == _karsi);
        _dolduruluyor = false;
        KisiYok.Visibility = uyan.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        AraIpucu.Visibility = Ara.Text == "" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UyariYaz(string yazi)
    {
        Uyari.Text = yazi;
        Uyari.Visibility = yazi == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string BasHarfler(string ad) =>
        string.Concat(ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(s => char.IsLetterOrDigit(s[0])).Take(2).Select(s => s[..1].ToUpper(CultureInfo.GetCultureInfo("tr-TR"))));

    private static string GunAdi(DateTime tarih) => tarih.Date == DateTime.Today ? "Bugün" : tarih.Date == DateTime.Today.AddDays(-1) ? "Dün"
        : tarih.ToString(tarih.Year == DateTime.Today.Year ? "d MMMM" : "d MMMM yyyy", CultureInfo.GetCultureInfo("tr-TR"));

    private static string Zaman(DateTime tarih) => tarih.Date == DateTime.Today ? tarih.ToString("HH:mm", CultureInfo.InvariantCulture)
        : tarih.Date == DateTime.Today.AddDays(-1) ? "Dün" : tarih.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    // ---------- Olaylar ----------

    private void Kisiler_SelectionChanged(object gonderen, SelectionChangedEventArgs e)
    {
        if (!_dolduruluyor && Kisiler.SelectedItem is Kisi kisi) Yenile(kisi.Id);
    }

    private void Ara_TextChanged(object gonderen, TextChangedEventArgs e) => KisileriSuz();

    private void Metin_TextChanged(object gonderen, TextChangedEventArgs e) => MetinIpucu.Visibility = Metin.Text == "" ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Hazır soru hemen gitmez, kutuya yazılır; kişi isterse değiştirir.</summary>
    private void Hazir_Click(object gonderen, RoutedEventArgs e)
    {
        Metin.Text = Dil.Cevir((string)((FrameworkElement)gonderen).DataContext);
        Metin.CaretIndex = Metin.Text.Length;
        Metin.Focus();
    }

    private void Hazir_MouseWheel(object gonderen, MouseWheelEventArgs e)
    {
        HazirAlani.ScrollToHorizontalOffset(HazirAlani.HorizontalOffset - e.Delta);
        e.Handled = true;
    }

    private void Konu_Click(object gonderen, RoutedEventArgs e)
    {
        if (((FrameworkElement)gonderen).DataContext is Satir { Konu.Ilan: { } ilan }) IlanIstendi?.Invoke(ilan);
    }

    private void KonuyuKaldir_Click(object gonderen, RoutedEventArgs e)
    {
        _yeniKonu = null;
        KonuyuYaz();
    }

    private void TalebeGit_Click(object gonderen, RoutedEventArgs e) => TalepIstendi?.Invoke();

    private void YolTarifi_Click(object gonderen, RoutedEventArgs e)
    {
        if (_konum is { } konum) Process.Start(new ProcessStartInfo(konum.YolTarifi) { UseShellExecute = true });
    }

    private void Gonder_Click(object gonderen, RoutedEventArgs e) => MesajGonder();

    /// <summary>Enter gönderir, Shift+Enter alt satıra geçer.</summary>
    private void Metin_KeyDown(object gonderen, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        if (Keyboard.Modifiers != ModifierKeys.Shift)
        {
            MesajGonder();
            return;
        }
        Metin.SelectedText = "\n";
        Metin.CaretIndex += Metin.SelectionLength;
    }

    private async void MesajGonder()
    {
        if (Uygulama.Hesap is not { } hesap || _karsi == 0 || !Gonder.IsEnabled || string.IsNullOrWhiteSpace(Metin.Text)) return;
        var (db, karsi, metin, konu) = (Uygulama.Db, _karsi, Metin.Text, _yeniKonu);
        Gonder.IsEnabled = false;
        var hata = "";
        try { await Task.Run(() => db.Mesajlar.Gonder(hesap, karsi, metin, konu)).ConfigureAwait(false); }
        catch (KayitHatasi h) { hata = h.Message; }
        await Dispatcher.InvokeAsync(() =>
        {
            Gonder.IsEnabled = true;
            UyariYaz(hata);
            if (hata != "") return; // yazılan silinmez, yeniden denenebilir
            if (_karsi == karsi)
            {
                Metin.Text = "";
                _yeniKonu = null;
                Metin.Focus();
            }
            Oku(true);
        });
    }
}
