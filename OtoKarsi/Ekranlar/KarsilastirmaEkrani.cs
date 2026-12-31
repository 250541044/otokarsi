using System.Data;
using System.Net;
using System.Windows.Forms.Integration;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using OtoKarsi.Pencereler;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>En fazla üç aracı sitedeki gibi "Corolla vs Civic" düzeninde yan yana gösterir: kartlar, öneri, tablo ve grafikler.</summary>
public class KarsilastirmaEkrani : XtraUserControl
{
    /// <summary>Yon: 1 büyük olan iyi, -1 küçük olan iyi, 0 karşılaştırılmaz.</summary>
    private record Ozellik(string Bolum, string Ad, Func<Arac, string> Metin, Func<Arac, double> Deger, int Yon);

    private const string Motor = "MOTOR VE PERFORMANS", Kira = "KİRALAMA", Deger = "ARAÇ DEĞERİ (ÖRNEK)", Puan = "PUANLAR (100 ÜZERİNDEN)", Genel = "GENEL BİLGİLER";
    private const int SolSutun = 230, SatirYuksekligi = 36, YuvaYuksekligi = 372;

    /// <summary>Tablonun satırları. Bazıları seçilen öbür araçlara, bütün listeye ya da ilanlara göre hesaplanır.</summary>
    private List<Ozellik> Ozellikler(List<Arac> secilenler)
    {
        var hepsi = Uygulama.Araclar.Hepsi;
        var enUcuz = secilenler.Min(a => a.Fiyat);
        var bilgi = OlcutBilgisi.Hazirla(secilenler, Uygulama.Araclar, _kiralar);
        return
        [
            new(Kira, "En düşük günlük kira", a => _kiralar is null ? "Bağlantı yok" : _kiralar.TryGetValue(a.Id, out var k) ? $"₺ {k.EnDusuk:N0}" : "İlan yok", a => (double)bilgi.GunlukKiralar.GetValueOrDefault(a.Id), -1),
            new(Kira, "Bir haftalık tutar", a => _kiralar?.TryGetValue(a.Id, out var k) == true ? $"₺ {k.EnDusuk * 7:N0}" : "–", a => (double)bilgi.GunlukKiralar.GetValueOrDefault(a.Id), -1),
            new(Kira, "Kiralık araç sayısı", a => _kiralar?.TryGetValue(a.Id, out var k) == true ? $"{k.Sayi} ilan" : "–", _ => 0, 0),
            new(Kira, "Şu an", Musaitlik, _ => 0, 0),
            new(Motor, "Beygir", a => $"{a.Beygir:N0} hp", a => a.Beygir, 1),
            new(Motor, "0-100 km/s", a => $"{a.SifirYuz:N1} sn", a => a.SifirYuz, -1),
            new(Motor, "Güç sırası", a => $"{hepsi.Count} modelde {hepsi.Count(x => x.Beygir > a.Beygir) + 1}.", _ => 0, 0),
            new(Motor, "Elektrikli menzil", a => a.Menzil > 0 ? $"{a.Menzil:N0} km" : "–", a => a.Menzil, 1),
            new(Motor, "Yakıt", a => a.YakitMetni, _ => 0, 0),
            .. Tavsiye.Olcutler.Select(o => new Ozellik(Puan, o.Ad, a => o.Puan(a, bilgi).ToString(), a => o.Puan(a, bilgi), 1)),
            new(Deger, "Araç değeri", a => $"₺ {a.Fiyat:N0}", a => (double)a.Fiyat, -1),
            new(Deger, "En ucuza göre fark", a => a.Fiyat == enUcuz ? "En ucuzu" : $"+ ₺ {a.Fiyat - enUcuz:N0}", _ => 0, 0),
            new(Deger, "Aynı kasadakiler içinde", KasaSirasi, _ => 0, 0),
            new(Genel, "Kasa", a => a.Kasa, _ => 0, 0),
            new(Genel, "Markanın ülkesi", a => a.Ulke, _ => 0, 0),
            new(Genel, "Üretim yeri", a => a.UretimYeri == "" ? "–" : a.UretimYeri, _ => 0, 0)
        ];

        string KasaSirasi(Arac a)
        {
            var ayniKasa = hepsi.Where(x => x.Kasa == a.Kasa).ToList();
            var sira = ayniKasa.Count(x => x.Fiyat < a.Fiyat) + 1;
            return $"{ayniKasa.Count} {a.Kasa} modelinde {(sira == 1 ? "en ucuzu" : $"{sira}. en ucuz")}";
        }

        string Musaitlik(Arac a)
        {
            var uyan = _ilanlar?.Where(i => i.AracId == a.Id).ToList() ?? [];
            if (uyan.Count == 0) return "–";
            var musait = uyan.Count(i => !i.Kirada);
            return musait == uyan.Count ? "Müsait" : musait > 0 ? $"{musait} müsait, {uyan.Count - musait} kirada" : uyan.OrderBy(i => i.BosalacagiGun ?? DateOnly.MaxValue).First().DurumAdi;
        }
    }

    /// <summary>İnternet kesilirse null döner, karşılaştırmanın kalanı yine çalışır.</summary>
    private static List<Ilan>? YayindakiIlanlar()
    {
        try { return Uygulama.Db.Ilanlar.Yayindakiler(); }
        catch (BaglantiHatasi) { return null; }
    }

    private readonly AracSeridi _yuvalar = new();
    private readonly LabelControl _baslik = new() { AllowHtmlString = true };
    private readonly LabelControl _aciklama = new() { AllowHtmlString = true, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly ToggleSwitch _sadeceFarklar = new() { Dock = DockStyle.Top, Height = 34 };
    private readonly GridControl _tablo = new() { Dock = DockStyle.Top };
    private readonly GridView _gorunum;
    private readonly PanelControl _bant = Panel(DockStyle.Top, 84), _icerik = Panel(DockStyle.Top, 0);
    private readonly XtraScrollableControl _kaydirma = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _kartSeridi, _grafikSeridi;
    private readonly ChartControl[] _grafikler = [Grafik(), Grafik(), Grafik()];
    private readonly TavsiyeKutusu _tavsiye = new();
    private readonly ElementHost _tavsiyeAlani;
    private readonly HashSet<(int Satir, string Kolon)> _enIyiler = [];
    private readonly HashSet<int> _bolumSatirlari = [];
    // İnternet yoksa ikisi de null
    private List<Ilan>? _ilanlar;
    private Dictionary<int, ModelIlanlari>? _kiralar;

    public KarsilastirmaEkrani()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1360, 760);

        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 28F);
        _bant.Controls.Add(_baslik);

        _gorunum = TabloyuKur();
        _kartSeridi = KartSeridi();
        _grafikSeridi = Serit(240, _grafikler);

        // Dock=Top olduğu için son eklenen en üstte durur
        _tavsiyeAlani = new ElementHost { Dock = DockStyle.Top, Height = 0, Child = _tavsiye };
        _tavsiye.Degisti += TavsiyeYuksekliginiAyarla;
        _icerik.Controls.AddRange([_grafikSeridi, _tablo, _tavsiyeAlani, _kartSeridi]);
        _icerik.AutoSize = true;
        _icerik.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _kaydirma.Controls.Add(_icerik);
        Controls.Add(_kaydirma);
        Controls.Add(_bant);
        ResumeLayout(false);

        Uygulama.KarsilastirmaDegisti += Yenile;
        Uygulama.AraclarDegisti += Yenile;
        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
        Yenile();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Uygulama.KarsilastirmaDegisti -= Yenile;
            Uygulama.AraclarDegisti -= Yenile;
            UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
        }
        base.Dispose(disposing);
    }

    // ---------- Yerleşim ----------

    /// <summary>İçerik geniş ekranda ortada, üst menüyle aynı hizada durur.</summary>
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_icerik is null) return;
        var kenar = Tema.KenarBoslugu(this);
        var pay = LogicalToDeviceUnits(8); // sütunların kendi iç boşluğu
        _baslik.Location = new Point(kenar, LogicalToDeviceUnits(16));
        _icerik.Padding = new Padding(kenar - pay, LogicalToDeviceUnits(18), kenar - pay, LogicalToDeviceUnits(24));
        SeritYuksekliginiAyarla();
        TavsiyeYuksekliginiAyarla();
    }

    /// <summary>Hazır karşılaştırmalar görünürken araç bölümü uzar.</summary>
    private void SeritYuksekliginiAyarla()
    {
        if (_kartSeridi is null) return;
        var genislik = (_kartSeridi.Width - LogicalToDeviceUnits(SolSutun)) * 96.0 / DeviceDpi;
        if (genislik > 100) _kartSeridi.Height = (int)Math.Ceiling(_yuvalar.GerekenYukseklik(genislik) * DeviceDpi / 96) + LogicalToDeviceUnits(16);
    }

    private void TavsiyeYuksekliginiAyarla()
    {
        if (_tavsiyeAlani is null) return;
        var genislik = _kartSeridi.Width * 96.0 / DeviceDpi;
        _tavsiyeAlani.Height = Uygulama.Karsilastirma.Count < 2 || genislik < 100 ? 0 : (int)Math.Ceiling(_tavsiye.GerekenYukseklik(genislik) * DeviceDpi / 96);
    }

    private GridView TabloyuKur()
    {
        var g = new GridView(_tablo);
        _tablo.MainView = g;
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.ShowIndicator = false;
        g.OptionsView.ShowColumnHeaders = false;
        g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        g.OptionsBehavior.Editable = false;
        g.OptionsSelection.EnableAppearanceFocusedCell = false;
        g.OptionsSelection.EnableAppearanceFocusedRow = false;
        g.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.False;
        g.FocusRectStyle = DrawFocusRectStyle.None;
        g.VertScrollVisibility = DevExpress.XtraGrid.Views.Base.ScrollVisibility.Never;
        g.BorderStyle = BorderStyles.NoBorder;
        _tablo.SizeChanged += (_, _) => SutunlariHizala();
        g.RowCellStyle += (_, e) =>
        {
            var ilk = e.Column.AbsoluteIndex == 0;
            if (_bolumSatirlari.Contains(e.RowHandle))
            {
                e.Appearance.ForeColor = Tema.AltinYazi;
                e.Appearance.FontStyleDelta = FontStyle.Bold;
                e.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
            }
            else if (ilk) e.Appearance.ForeColor = Tema.Renk("Metin3");
            else if (_enIyiler.Contains((e.RowHandle, e.Column.FieldName)))
            {
                e.Appearance.ForeColor = Tema.AltinYazi;
                e.Appearance.FontStyleDelta = FontStyle.Bold;
            }
        };
        return g;
    }

    /// <summary>Solda açıklama ve "sadece farklar" anahtarı, sağda üç araç yuvası.</summary>
    private TableLayoutPanel KartSeridi()
    {
        _sadeceFarklar.Properties.OnText = _sadeceFarklar.Properties.OffText = "Sadece farkları göster";
        _sadeceFarklar.Properties.GlyphAlignment = HorzAlignment.Near;
        _sadeceFarklar.Toggled += (_, _) => TabloyuYenile(SeciliAraclar());
        _aciklama.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        _aciklama.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        var sol = Panel(DockStyle.Fill, 0);
        sol.Margin = new Padding(0);
        sol.Padding = new Padding(8, 0, 8, 16);
        _aciklama.Padding = new Padding(0, 10, 0, 0);
        sol.Controls.Add(_aciklama);
        sol.Controls.Add(_sadeceFarklar);
        _yuvalar.SecIstendi += yuva =>
        {
            if (AracSecForm.Sec(FindForm()!, Uygulama.Karsilastirma, yuva) is { } secilen) Uygulama.KarsilastirmaAyarla(secilen);
        };
        _yuvalar.CikarIstendi += id => Uygulama.KarsilastirmaDegistir(id);
        _yuvalar.HazirSecildi += Uygulama.KarsilastirmaAyarla;
        return Serit(YuvaYuksekligi, [sol, new ElementHost { Dock = DockStyle.Fill, Margin = new Padding(0), Child = _yuvalar }], SolSutun);
    }

    /// <summary>Kutuları yan yana eşit genişlikte dizer. İlk sütuna sabit genişlik verilebilir.</summary>
    private static TableLayoutPanel Serit(int yukseklik, Control[] kutular, int ilkGenislik = 0)
    {
        var serit = new TableLayoutPanel { Dock = DockStyle.Top, Height = yukseklik, ColumnCount = kutular.Length, RowCount = 1, Margin = new Padding(0) };
        serit.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        for (var i = 0; i < kutular.Length; i++)
        {
            serit.ColumnStyles.Add(i == 0 && ilkGenislik > 0 ? new ColumnStyle(SizeType.Absolute, ilkGenislik) : new ColumnStyle(SizeType.Percent, 100F));
            serit.Controls.Add(kutular[i], i, 0);
        }
        return serit;
    }

    private static PanelControl Panel(DockStyle yer, int yukseklik) => new() { Dock = yer, Height = yukseklik, BorderStyle = BorderStyles.NoBorder };

    private static ChartControl Grafik()
    {
        var grafik = new ChartControl { Dock = DockStyle.Fill, BorderOptions = { Visibility = DefaultBoolean.False } };
        grafik.Legend.Visibility = DefaultBoolean.False;
        grafik.Titles.Add(new ChartTitle { DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 11F) });
        return grafik;
    }

    /// <summary>Tablo bütün satırları gösterecek kadar uzar, kaydırmayı sayfa yapar.</summary>
    private void TabloYuksekliginiAyarla()
    {
        var olcu = (GridViewInfo)_gorunum.GetViewInfo();
        _tablo.Height = _gorunum.DataRowCount == 0 ? 0 : olcu.CalcRealViewHeight(new Rectangle(0, 0, _tablo.Width, 5000));
    }

    /// <summary>Tablo sütunları üstteki kartların tam altına gelir.</summary>
    private void SutunlariHizala()
    {
        if (_gorunum.Columns.Count < 2) return;
        var ilk = LogicalToDeviceUnits(SolSutun);
        _gorunum.Columns[0].Width = ilk;
        for (var i = 1; i < _gorunum.Columns.Count; i++) _gorunum.Columns[i].Width = (_tablo.Width - ilk) / (_gorunum.Columns.Count - 1);
    }

    // ---------- Veri ----------

    private void TemaDegisti(object? gonderen, EventArgs e) => Yenile();

    private static List<Arac> SeciliAraclar() =>
        Uygulama.Karsilastirma.Select(id => Uygulama.Araclar.Hepsi.First(a => a.Id == id)).ToList();

    /// <summary>Sayfa her açıldığında da çağrılır, ilan satırları güncel kalır.</summary>
    public void Yenile()
    {
        // Silinen araç, liste temizlenene kadar kısa süre karşılaştırmada kalabilir
        if (Uygulama.Karsilastirma.Any(id => Uygulama.Araclar.Hepsi.All(a => a.Id != id))) return;

        var araclar = SeciliAraclar();
        _ilanlar = araclar.Count == 0 ? null : YayindakiIlanlar();
        _kiralar = _ilanlar?.GroupBy(i => i.AracId).ToDictionary(g => g.Key, g => new ModelIlanlari(g.Count(), g.Min(i => i.Fiyat)));
        _yuvalar.Goster(araclar, _ilanlar);
        SeritYuksekliginiAyarla();
        _sadeceFarklar.Visible = araclar.Count >= 2;

        _bant.Appearance.BackColor = Tema.Renk("Bant");
        var altin = ColorTranslator.ToHtml(Tema.AltinYazi);
        _baslik.Text = araclar.Count == 0 ? "Karşılaştır" : string.Join($" <color={altin}>vs</color> ", araclar.Select(a => WebUtility.HtmlEncode(a.Model)));
        _aciklama.Text = araclar.Count < 2
            ? string.Join("<br><br>", new[] { "Araçlarını seç", "Farkları yan yana gör", "Sana uyanı öğren" }.Select((adim, i) => $"<color={altin}><b>{i + 1}</b></color>   {adim}"))
            : $"<color={altin}><b>▲</b></color>  Daha iyi değer<br>Kiralar ilanlardan gelir. Araç değeri ve teknik bilgiler örnektir.";
        if (araclar.Count >= 2) _tavsiye.Goster(araclar, _kiralar);
        else TavsiyeYuksekliginiAyarla();
        TabloyuYenile(araclar);
        GrafikleriYenile(araclar);
    }

    private void TabloyuYenile(List<Arac> araclar)
    {
        var veri = new DataTable();
        veri.Columns.Add("Ozellik");
        for (var i = 0; i < Uygulama.EnFazlaKarsilastirma; i++) veri.Columns.Add($"A{i}");

        _enIyiler.Clear();
        _bolumSatirlari.Clear();
        var gosterilecek = araclar.Count == 0 ? [] : Ozellikler(araclar).Where(o => !_sadeceFarklar.IsOn || araclar.Select(o.Metin).Distinct().Count() > 1);
        foreach (var bolum in gosterilecek.GroupBy(o => o.Bolum))
        {
            _bolumSatirlari.Add(veri.Rows.Count);
            veri.Rows.Add(Dil.Cevir(bolum.Key));
            foreach (var o in bolum)
            {
                var iyiler = EnIyiler(o, araclar);
                foreach (var i in iyiler) _enIyiler.Add((veri.Rows.Count, $"A{i}"));
                veri.Rows.Add([Dil.Cevir(o.Ad), .. araclar.Select((a, i) => (iyiler.Contains(i) ? "▲ " : "") + Dil.Cevir(o.Metin(a)))]);
            }
        }

        _gorunum.Columns.Clear();
        _tablo.DataSource = veri;
        _gorunum.PopulateColumns();
        _gorunum.RowHeight = SatirYuksekligi;
        TabloYuksekliginiAyarla();
        SutunlariHizala();
    }

    /// <summary>En iyi değere sahip araçların sırası. Hepsi eşitse kimse öne çıkmaz.</summary>
    private static List<int> EnIyiler(Ozellik o, List<Arac> araclar)
    {
        var degerler = araclar.Select(a => o.Deger(a) * o.Yon).ToList();
        var enIyi = degerler.Max();
        return o.Yon == 0 || degerler.All(d => d == enIyi) ? [] : Enumerable.Range(0, degerler.Count).Where(i => degerler[i] == enIyi).ToList();
    }

    private void GrafikleriYenile(List<Arac> araclar)
    {
        _grafikSeridi.Height = araclar.Count > 0 ? LogicalToDeviceUnits(240) : 0;
        if (araclar.Count == 0) return;
        if (araclar.All(a => _kiralar?.ContainsKey(a.Id) == true)) Ciz(_grafikler[0], "Günlük kira (₺)", a => (double)_kiralar![a.Id].EnDusuk, "{V:N0}");
        else Ciz(_grafikler[0], "Araç değeri (milyon ₺, örnek)", a => (double)a.Fiyat / 1_000_000, "{V:N2}");
        Ciz(_grafikler[1], "Beygir (hp)", a => a.Beygir, "{V:N0}");
        Ciz(_grafikler[2], "0-100 (saniye, kısa olan hızlı)", a => a.SifirYuz, "{V:N1}");

        void Ciz(ChartControl grafik, string baslik, Func<Arac, double> deger, string bicim)
        {
            grafik.BackColor = Tema.Renk("Zemin");
            grafik.Titles[0].Text = Dil.Cevir(baslik);
            grafik.Series.Clear();
            var seri = new Series(baslik, ViewType.Bar) { LabelsVisibility = DefaultBoolean.True };
            seri.Label.TextPattern = bicim;
            ((SideBySideBarSeriesLabel)seri.Label).Position = BarSeriesLabelPosition.Top;
            seri.Points.AddRange(araclar.Select(a => new SeriesPoint(a.TamAd, deger(a))).ToArray());
            grafik.Series.Add(seri);
            var cubuk = (BarSeriesView)seri.View;
            cubuk.Color = Tema.Altin;
            cubuk.FillStyle.FillMode = FillMode.Solid;
            cubuk.BarWidth = 0.45;
            ((XYDiagram)grafik.Diagram).AxisY.Visibility = DefaultBoolean.False;
        }
    }
}
