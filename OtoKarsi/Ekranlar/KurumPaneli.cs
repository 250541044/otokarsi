using System.Windows.Forms.Integration;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraTab;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Kurumun işlerini yürüttüğü sayfa: özet, gelen talepler, ilanlar, mesajlar, yorumlar ve kurum bilgileri.</summary>
public class KurumPaneli : PanelEkrani
{
    private readonly OzetKartlari _kartlar = new();
    private readonly ChartControl _grafik = new() { Dock = DockStyle.Fill, BorderOptions = { Visibility = DefaultBoolean.False } };
    private readonly KurumTalepleri _talepler = new();
    private readonly IlanTablosu _ilanlar = new();
    private readonly YorumListesi _yorumlar = new();
    private readonly KurumBilgileri _bilgiler = new();
    private readonly XtraTabPage _ozetSekmesi, _talepSekmesi, _ilanSekmesi, _yorumSekmesi, _bilgiSekmesi;

    public event Action? HaritaIstendi;

    public KurumPaneli()
    {
        var ozet = new PanelControl { BorderStyle = BorderStyles.NoBorder };
        ozet.Controls.AddRange([_grafik, new ElementHost { Dock = DockStyle.Top, Height = 216, Child = _kartlar }]);
        _grafik.Titles.Add(new ChartTitle { Text = Dil.Cevir("Son 6 ayda gelen talepler"), DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 11F) });
        _ozetSekmesi = Sekme("Özet", ozet);
        _talepSekmesi = Sekme("Talepler", _talepler);
        _ilanSekmesi = Sekme("İlanlarım", _ilanlar);
        MesajSekmesiEkle();
        _yorumSekmesi = Sekme("Yorumlar", _yorumlar);
        _bilgiSekmesi = Sekme("Kurum bilgileri", _bilgiler);
        _talepler.MesajIstendi += MesajlariAc;
        _talepler.Degisti += BildirimYenile;
        _bilgiler.HaritaIstendi += () => HaritaIstendi?.Invoke();
        _bilgiler.Kaydedildi += Yenile;
        Bitir();
    }

    protected override string Baslik => Uygulama.Hesap is KurumHesabi { Onayli: false } k ? $"{k.Unvan} · onay bekliyor" : Uygulama.Hesap!.GorunenAd;

    protected override void SekmeleriYenile()
    {
        if (Uygulama.Hesap is not KurumHesabi kurum) return;
        if (AcikMi(_ozetSekmesi)) OzetiGoster(Uygulama.Db.Talepler.Ozet(kurum.Id));
        if (AcikMi(_talepSekmesi)) _talepler.Listele();
        if (AcikMi(_ilanSekmesi)) _ilanlar.Listele();
        if (AcikMi(_yorumSekmesi)) _yorumlar.Goster(kurum.Id);
        if (AcikMi(_bilgiSekmesi)) _bilgiler.Goster(kurum);
    }

    private void OzetiGoster(KurumOzeti ozet)
    {
        _kartlar.Goster(ozet);
        _grafik.BackColor = Tema.Renk("Zemin");
        _grafik.Titles[0].TextColor = Tema.Renk("Metin2");
        _grafik.Series.Clear();
        foreach (var (ad, renk, deger) in new (string, Color, Func<(string Ay, int Kiralama, int Satis), int>)[]
                 { ("Kiralama", Tema.Altin, a => a.Kiralama), ("Satın alma", Tema.Renk("Soluk"), a => a.Satis) })
        {
            var seri = new Series(Dil.Cevir(ad), ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative, View = new SideBySideBarSeriesView { Color = renk, FillStyle = { FillMode = FillMode.Solid } } };
            foreach (var ay in ozet.Aylar) seri.Points.Add(new SeriesPoint(Dil.Cevir(ay.Ay), deger(ay)));
            _grafik.Series.Add(seri);
        }
        if (_grafik.Diagram is not XYDiagram cizim) return;
        cizim.DefaultPane.BackColor = Tema.Renk("Zemin");
        cizim.DefaultPane.BorderVisible = false;
        cizim.AxisY.WholeRange.SetMinMaxValues(0, Math.Max(5, ozet.Aylar.Max(a => Math.Max(a.Kiralama, a.Satis)) + 1));
        cizim.AxisY.NumericScaleOptions.AutoGrid = false;
        cizim.AxisY.NumericScaleOptions.GridSpacing = Math.Max(1, ozet.Aylar.Max(a => Math.Max(a.Kiralama, a.Satis)) / 5);
        cizim.AxisY.GridLines.Color = Tema.Renk("Cizgi3");
        foreach (var eksen in new AxisBase[] { cizim.AxisX, cizim.AxisY }) eksen.Label.TextColor = Tema.Renk("Metin3");
        _grafik.Legend.BackColor = Tema.Renk("Zemin");
        _grafik.Legend.TextColor = Tema.Renk("Metin2");
        _grafik.Legend.Border.Visibility = DefaultBoolean.False;
    }
}

/// <summary>Kurumun ilanlarda ve haritada görünen bilgileri.</summary>
public class KurumBilgileri : AyarBolumu
{
    private readonly TextEdit _unvan = new() { Dock = DockStyle.Top }, _telefon = new() { Dock = DockStyle.Top }, _adres = new() { Dock = DockStyle.Top }, _saatler = new() { Dock = DockStyle.Top };
    private readonly ComboBoxEdit _sehir = new() { Dock = DockStyle.Top };
    private readonly MemoEdit _hakkinda = new() { Dock = DockStyle.Top, Height = 86, Properties = { ScrollBars = ScrollBars.None } };
    private readonly SimpleButton _kaydet = new() { Dock = DockStyle.Left, Width = 170 }, _harita = new() { Dock = DockStyle.Left, Width = 220, Text = "Yerimi haritada işaretle" };
    private KurumHesabi? _kurum;

    public event Action? HaritaIstendi;
    public event Action? Kaydedildi;

    public KurumBilgileri()
    {
        Tema.AnaDugme(_kaydet, "Kaydet");
        _telefon.Properties.MaskSettings.Configure<DevExpress.XtraEditors.Mask.MaskSettings.Simple>(m => m.MaskExpression = "0000 000 00 00");
        Kutular.Liste(_sehir, Iller.Hepsi);
        _saatler.Properties.NullValuePrompt = "Örnek: Hafta içi 09.00 - 19.00";
        _adres.Properties.MaxLength = 200;
        _saatler.Properties.MaxLength = 100;
        _hakkinda.Properties.MaxLength = 600;
        _kaydet.Click += (_, _) => Kaydet();
        _harita.Click += (_, _) => HaritaIstendi?.Invoke();
        Diz(Etiket("Kurum adı"), _unvan, Etiket("Telefon"), _telefon, Etiket("Şehir"), _sehir, Etiket("Adres"), _adres, Etiket("Çalışma saatleri"), _saatler,
            Etiket("Hakkında"), _hakkinda, Etiket(""), Dugmeler(_kaydet, _harita));
    }

    public override void Yenile() => Durum.Text = "Bu bilgileri ilanlarını açan müşteriler görür.";

    public void Goster(KurumHesabi kurum)
    {
        if (_kurum?.Id == kurum.Id) return; // yazılanlar silinmesin
        _kurum = kurum;
        _unvan.Text = kurum.Unvan;
        _telefon.Text = kurum.Telefon;
        _sehir.EditValue = kurum.Sehir;
        _adres.Text = kurum.Adres;
        _saatler.Text = kurum.CalismaSaatleri;
        _hakkinda.Text = kurum.Hakkinda;
        _harita.Visible = kurum.KurumTuru == KurumTuru.RentACar;
        Bildir("", false);
    }

    private void Kaydet()
    {
        if (Uygulama.Db.Hesaplar.Getir(_kurum!.Id) is not KurumHesabi kurum) return;
        (kurum.Unvan, kurum.Telefon, kurum.Sehir) = (_unvan.Text, _telefon.Text, Kutular.Metin(_sehir));
        (kurum.Adres, kurum.CalismaSaatleri, kurum.Hakkinda) = (_adres.Text, _saatler.Text, _hakkinda.Text);
        try
        {
            Uygulama.Db.Hesaplar.KurumBilgisiKaydet(kurum);
            Uygulama.HesapAyarla(Uygulama.Db.Hesaplar.Getir(kurum.Id));
            Kaydedildi?.Invoke();
            Bildir("Kaydedildi.", false);
        }
        catch (KayitHatasi hata) { Bildir(hata.Message, true); }
    }
}
