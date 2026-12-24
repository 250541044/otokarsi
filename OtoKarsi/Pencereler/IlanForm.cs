using System.Data.Common;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using Microsoft.EntityFrameworkCore;
using OtoKarsi.Ekranlar;

namespace OtoKarsi.Pencereler;

/// <summary>Kurumun yeni ilan verdiği ya da ilanını değiştirdiği pencere. Marka ve model listeden seçilir.</summary>
public class IlanForm : XtraForm
{
    private static readonly string[] RenkAdlari =
        ["Bej", "Beyaz", "Bordo", "Gri", "Gümüş", "Kahverengi", "Kırmızı", "Lacivert", "Mavi", "Mor", "Sarı", "Siyah", "Turuncu", "Yeşil"];

    private readonly Ilan _ilan;
    private readonly KurumHesabi _kurum;
    private readonly RadioGroup _tur = new();
    private readonly ComboBoxEdit _marka = new(), _donanim = new(), _yakit = new(), _vites = new(), _renk = new(), _sehir = new();
    private readonly SearchLookUpEdit _model = new();
    private readonly SpinEdit _yil = new(), _kilometre = new(), _fiyat = new();
    private readonly MemoEdit _aciklama = new();
    private readonly FotoSecici _foto = new();
    private readonly DXErrorProvider _hatalar = new();
    private readonly Dictionary<string, Control> _alanlar;

    public IlanForm(Ilan ilan, KurumHesabi kurum)
    {
        _ilan = ilan;
        _kurum = kurum;
        _alanlar = new()
        {
            [nameof(Ilan.AracId)] = _model, [nameof(Ilan.Yakit)] = _yakit, [nameof(Ilan.Yil)] = _yil, [nameof(Ilan.Kilometre)] = _kilometre,
            [nameof(Ilan.Renk)] = _renk, [nameof(Ilan.Fiyat)] = _fiyat, [nameof(Ilan.Sehir)] = _sehir
        };
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = ilan.Id == 0 ? "İlan ver" : "İlanı düzenle";
        ClientSize = new Size(860, 640);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        _hatalar.ContainerControl = this;

        KutulariHazirla();
        foreach (var kutu in _alanlar.Values.Cast<BaseEdit>()) kutu.EditValueChanged += (_, _) => _hatalar.SetError(kutu, "");
        Controls.Add(Alanlar());
        Controls.Add(_foto);
        ResumeLayout(false);
        Doldur();
    }

    private void KutulariHazirla()
    {
        foreach (var tur in _kurum.IlanTurleri)
            _tur.Properties.Items.Add(new RadioGroupItem(tur, tur == IlanTuru.Satilik ? "Satılık" : "Kiralık (günlük fiyat)"));
        _tur.Properties.BorderStyle = BorderStyles.NoBorder;

        Kutular.Liste(_marka, [Kutular.TumMarkalar, .. Uygulama.Araclar.Markalar()], 14);
        _marka.SelectedIndexChanged += (_, _) => MarkaDegisti();

        var p = _model.Properties;
        p.DataSource = Uygulama.Araclar.Hepsi;
        p.ValueMember = nameof(Arac.Id);
        p.DisplayMember = nameof(Arac.TamAd);
        p.NullText = "";
        p.NullValuePrompt = "Listeden model seç";
        p.ShowClearButton = false;
        p.ShowAddNewButton = false;
        p.PopupFormSize = new Size(640, 380);
        var liste = (GridView)p.PopupView;
        liste.OptionsView.ShowGroupPanel = false;
        liste.OptionsView.ShowIndicator = false;
        foreach (var (alan, baslik, genislik) in new[]
                 {
                     (nameof(Arac.Marka), "Marka", 110), (nameof(Arac.Model), "Model", 150), (nameof(Arac.Kasa), "Kasa", 100),
                     (nameof(Arac.YakitMetni), "Yakıt", 140), (nameof(Arac.Beygir), "Beygir", 70)
                 })
        {
            liste.Columns.AddVisible(alan, baslik).Width = genislik;
        }
        _model.EditValueChanged += (_, _) => ModelDegisti();

        _donanim.Properties.NullValuePrompt = "İsteğe bağlı. Örneğin: Dream, Elegance";
        Kutular.Liste(_yakit, []);
        Kutular.Liste(_vites, Enum.GetNames<Vites>());
        Kutular.Liste(_renk, RenkAdlari, 14);
        Kutular.Liste(_sehir, Iller.Hepsi, 14);
        Kutular.Sayi(_yil, 1, DateTime.Now.Year + 1, "{0:0}");
        Kutular.Sayi(_kilometre, 1000, 2_000_000, "{0:N0} km");
        Kutular.Sayi(_fiyat, 1000, 1_000_000_000, "₺ {0:N0}");
        _aciklama.Properties.MaxLength = 1000;
        _aciklama.Properties.NullValuePrompt = "Aracın durumu, bakımı, hasar kaydı...";
    }

    private LayoutControl Alanlar()
    {
        var kaydet = new SimpleButton();
        Tema.AnaDugme(kaydet, _ilan.Id == 0 ? "İlanı yayınla" : "Kaydet");
        kaydet.Click += (_, _) => Kaydet();
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel };
        AcceptButton = kaydet;
        CancelButton = vazgec;

        var duzen = new LayoutControl { Dock = DockStyle.Fill, AllowCustomization = false };
        duzen.Root.GroupBordersVisible = false;
        foreach (var (ad, kutu) in new (string, Control)[]
                 {
                     ("İlan türü", _tur), ("Marka", _marka), ("Model", _model), ("Donanım paketi", _donanim), ("Yakıt", _yakit), ("Vites", _vites),
                     ("Yıl", _yil), ("Kilometre", _kilometre), ("Renk", _renk), ("Fiyat", _fiyat), ("Şehir", _sehir)
                 })
        {
            duzen.Root.AddItem(ad, kutu);
        }
        var aciklama = duzen.Root.AddItem("Açıklama", _aciklama);
        aciklama.AppearanceItemCaption.TextOptions.VAlignment = VertAlignment.Top;
        var sol = duzen.Root.AddItem("", vazgec);
        sol.TextVisible = false;
        duzen.Root.AddItem("", kaydet, sol, DevExpress.XtraLayout.Utils.InsertType.Right).TextVisible = false;
        return duzen;
    }

    private void Doldur()
    {
        _tur.EditValue = _kurum.IlanTurleri.Contains(_ilan.Tur) ? _ilan.Tur : _kurum.IlanTurleri[0];
        _model.EditValue = _ilan.AracId == 0 ? null : _ilan.AracId;
        _donanim.Text = _ilan.Donanim;
        if (_ilan.Yakit != "") Sec(_yakit, _ilan.Yakit);
        _vites.SelectedIndex = (int)_ilan.Vites;
        Sec(_renk, _ilan.Renk);
        Sec(_sehir, _ilan.Sehir == "" ? _kurum.Sehir : _ilan.Sehir);
        _yil.Value = _ilan.Yil == 0 ? DateTime.Now.Year : _ilan.Yil;
        _kilometre.Value = _ilan.Kilometre;
        _fiyat.Value = _ilan.Fiyat;
        _aciklama.Text = _ilan.Aciklama;
        if (_ilan.FotografNo > 0) _foto.Goster(Resimler.IlanFotografi(_ilan, 960, 540));
    }

    private static void Sec(ComboBoxEdit kutu, string deger) => kutu.SelectedIndex = kutu.Properties.Items.IndexOf(deger);

    private Arac? SeciliArac => _model.EditValue is int id ? Uygulama.Araclar.Bul(id) : null;

    private void MarkaDegisti()
    {
        var marka = Kutular.Secim(_marka);
        _model.Properties.DataSource = marka is null ? Uygulama.Araclar.Hepsi : Uygulama.Araclar.Hepsi.Where(a => a.Marka == marka).ToList();
        if (marka is not null && SeciliArac is { } arac && arac.Marka != marka) _model.EditValue = null;
    }

    /// <summary>Model seçilince markası, yakıt seçenekleri ve bilinen donanım paketleri kendiliğinden gelir.</summary>
    private void ModelDegisti()
    {
        var arac = SeciliArac;
        if (arac is not null) Sec(_marka, arac.Marka);
        Kutular.Doldur(_yakit, arac?.Yakitlar ?? []);
        _donanim.Properties.Items.Clear();
        if (arac is null) return;
        _donanim.Properties.Items.AddRange(Uygulama.Db.Ilanlar.Donanimlar(arac.Id));
        if (_foto.YeniYol is null && _ilan.FotografNo == 0) _foto.Goster(Resimler.Yukle(arac.ResimYolu));
    }

    private void Kaydet()
    {
        var yeni = new Ilan
        {
            Id = _ilan.Id, Yayinda = _ilan.Yayinda, Tur = (IlanTuru)_tur.EditValue, AracId = SeciliArac?.Id ?? 0,
            Donanim = _donanim.Text.Trim(), Yakit = _yakit.Text, Vites = (Vites)Math.Max(0, _vites.SelectedIndex), Yil = (int)_yil.Value,
            Kilometre = (int)_kilometre.Value, Renk = _renk.Text, Fiyat = _fiyat.Value, Sehir = _sehir.Text, Aciklama = _aciklama.Text.Trim()
        };
        _hatalar.ClearErrors();
        foreach (var (alan, mesaj) in yeni.Hatalar()) _hatalar.SetError(_alanlar[alan], mesaj);
        if (_hatalar.HasErrors) return;

        try
        {
            Uygulama.Db.Ilanlar.Kaydet(yeni, _kurum, _foto.YeniYol is null ? null : Resimler.JpegYap(_foto.YeniYol, 1280));
            DialogResult = DialogResult.OK;
        }
        catch (Exception hata) when (hata is KayitHatasi or IOException or UnauthorizedAccessException or DbException or DbUpdateException)
        {
            XtraMessageBox.Show(this, hata is KayitHatasi ? hata.Message : $"İlan kaydedilemedi: {hata.Message}", "İlan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
