using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using OtoKarsi.Veri;

namespace OtoKarsi.Pencereler;

/// <summary>Yeni araç ekleme ve var olan aracı düzenleme penceresi.</summary>
public class AracDuzenleForm : XtraForm
{
    private readonly Arac _arac;
    private readonly ComboBoxEdit _marka = new(), _ulke = new(), _kasa = new();
    private readonly CheckedComboBoxEdit _yakit = new();
    private readonly TextEdit _model = new(), _uretimYeri = new(), _kunye = new();
    private readonly SpinEdit _fiyat = new(), _beygir = new(), _sifirYuz = new(), _menzil = new();
    private readonly PictureEdit _foto = new() { Dock = DockStyle.Top, Height = 190, BorderStyle = BorderStyles.NoBorder };
    private readonly DXErrorProvider _hatalar = new();
    private string? _yeniFoto;

    public AracDuzenleForm(Arac arac)
    {
        _arac = arac;
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = arac.Id == 0 ? "Yeni araç" : $"Düzenle: {arac.TamAd}";
        ClientSize = new Size(820, 510);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        _hatalar.ContainerControl = this;

        var d = Uygulama.Araclar;
        _marka.Properties.Items.AddRange(d.Markalar());
        _ulke.Properties.Items.AddRange(d.Ulkeler());
        _kasa.Properties.Items.AddRange(d.Kasalar());
        _yakit.Properties.SelectAllItemVisible = false;
        foreach (var y in d.Yakitlar()) _yakit.Properties.Items.Add(y);
        // Bilinen bir marka seçilince ülkesi kendiliğinden gelsin
        _marka.SelectedIndexChanged += (_, _) =>
        {
            if (d.Hepsi.FirstOrDefault(a => a.Marka == _marka.Text) is { } ayni) _ulke.Text = ayni.Ulke;
        };
        SayiKutusu(_fiyat, 10_000, 1_000_000_000, "₺ {0:N0}");
        SayiKutusu(_beygir, 5, 3000, "{0:N0} hp");
        SayiKutusu(_sifirYuz, 0.1m, 60, "{0:N1} sn");
        SayiKutusu(_menzil, 10, 2000, "{0:N0} km");

        Controls.Add(Alanlar());
        Controls.Add(FotoPaneli());
        ResumeLayout(false);
        Doldur();
    }

    private LayoutControl Alanlar()
    {
        var kaydet = new SimpleButton();
        Tema.AnaDugme(kaydet, "Kaydet");
        kaydet.Click += (_, _) => Kaydet();
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel };
        AcceptButton = kaydet;
        CancelButton = vazgec;

        var duzen = new LayoutControl { Dock = DockStyle.Fill, AllowCustomization = false };
        duzen.Root.GroupBordersVisible = false;
        foreach (var (ad, kutu) in new (string, Control)[]
                 {
                     ("Marka", _marka), ("Model", _model), ("Markanın ülkesi", _ulke), ("Kasa", _kasa), ("Yakıt", _yakit), ("Fiyat", _fiyat),
                     ("Beygir", _beygir), ("0-100 süresi", _sifirYuz), ("Elektrikli menzil", _menzil), ("Üretim yeri", _uretimYeri), ("Fotoğraf künyesi", _kunye)
                 })
        {
            duzen.Root.AddItem(ad, kutu);
        }
        duzen.Root.AddItem(new EmptySpaceItem());
        var sol = duzen.Root.AddItem("", vazgec);
        sol.TextVisible = false;
        duzen.Root.AddItem("", kaydet, sol, DevExpress.XtraLayout.Utils.InsertType.Right).TextVisible = false;
        return duzen;
    }

    private PanelControl FotoPaneli()
    {
        _foto.Properties.SizeMode = PictureSizeMode.Zoom;
        _foto.Properties.ShowMenu = false;
        _foto.Properties.NullText = "Fotoğraf yok";
        var sec = new SimpleButton { Text = "Fotoğraf seç", Dock = DockStyle.Top, Height = 40 };
        sec.Click += (_, _) => FotoSec();
        var panel = new PanelControl { Dock = DockStyle.Right, Width = 320, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12) };
        panel.Controls.Add(sec);
        panel.Controls.Add(_foto);
        return panel;
    }

    private static void SayiKutusu(SpinEdit kutu, decimal artis, decimal enCok, string bicim)
    {
        var p = kutu.Properties;
        p.Increment = artis;
        p.MinValue = 0;
        p.MaxValue = enCok;
        p.IsFloatValue = artis % 1 != 0;
        p.DisplayFormat.FormatType = FormatType.Numeric;
        p.DisplayFormat.FormatString = bicim;
    }

    private void Doldur()
    {
        _marka.Text = _arac.Marka;
        _model.Text = _arac.Model;
        _ulke.Text = _arac.Ulke;
        _kasa.Text = _arac.Kasa;
        _yakit.SetEditValue(_arac.YakitMetni);
        _fiyat.Value = _arac.Fiyat;
        _beygir.Value = _arac.Beygir;
        _sifirYuz.Value = (decimal)_arac.SifirYuz;
        _menzil.Value = _arac.Menzil;
        _uretimYeri.Text = _arac.UretimYeri;
        _kunye.Text = _arac.FotografKunyesi;
        _foto.Image = Resimler.Yukle(_arac.ResimYolu);
    }

    private void FotoSec()
    {
        using var pencere = new OpenFileDialog { Title = "Araç fotoğrafı seç", Filter = "Resimler|*.jpg;*.jpeg;*.png" };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;
        if (Resimler.Yukle(pencere.FileName) is not { } resim)
        {
            XtraMessageBox.Show(this, "Bu dosya resim olarak açılamadı.", "Fotoğraf", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _yeniFoto = pencere.FileName;
        _foto.Image = resim;
        _kunye.Text = ""; // eski fotoğrafın künyesi yeni fotoğrafa yazılmasın
    }

    private void Kaydet()
    {
        var yakitlar = _yakit.Properties.Items.GetCheckedValues().Select(y => y.ToString()!).ToList();
        _hatalar.ClearErrors();
        Zorunlu(_marka, _marka.Text.Trim() != "", "Marka yaz.");
        Zorunlu(_model, _model.Text.Trim() != "", "Model yaz.");
        Zorunlu(_ulke, _ulke.Text.Trim() != "", "Ülke yaz.");
        Zorunlu(_kasa, _kasa.Text.Trim() != "", "Kasa tipi yaz.");
        Zorunlu(_yakit, yakitlar.Count > 0, "En az bir yakıt seç.");
        Zorunlu(_fiyat, _fiyat.Value > 0, "Fiyat 0'dan büyük olmalı.");
        Zorunlu(_beygir, _beygir.Value > 0, "Beygir 0'dan büyük olmalı.");
        Zorunlu(_sifirYuz, _sifirYuz.Value > 0, "Süre 0'dan büyük olmalı.");
        if (_hatalar.HasErrors) return;

        _arac.Marka = _marka.Text.Trim();
        _arac.Model = _model.Text.Trim();
        _arac.Ulke = _ulke.Text.Trim();
        _arac.Kasa = _kasa.Text.Trim();
        _arac.Yakitlar = yakitlar;
        _arac.Fiyat = _fiyat.Value;
        _arac.Beygir = (int)_beygir.Value;
        _arac.SifirYuz = (double)_sifirYuz.Value;
        _arac.Menzil = (int)_menzil.Value;
        _arac.UretimYeri = _uretimYeri.Text.Trim();
        _arac.FotografKunyesi = _kunye.Text.Trim();
        _arac.Logo = Uygulama.Araclar.Hepsi.FirstOrDefault(a => a.Marka == _arac.Marka && a.Logo != "")?.Logo ?? "";

        try
        {
            if (_yeniFoto is not null)
            {
                // Fotoğraf programın klasörüne benzersiz adla kopyalanır; asıl dosya silinse de kalır
                var ad = $"{Guid.NewGuid():N}{Path.GetExtension(_yeniFoto).ToLowerInvariant()}";
                File.Copy(_yeniFoto, Path.Combine(AracDeposu.KaynakKlasoru, "Resimler", ad));
                _arac.Resim = ad;
            }
            Uygulama.Db.Araclar.Kaydet(_arac);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or System.Data.Common.DbException or Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            XtraMessageBox.Show(this, $"Araç kaydedilemedi: {hata.Message}", "Kaydetme hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Uygulama.AraclariYenile(); // kaydedilemeyen değerler listede görünmesin
            return;
        }
        DialogResult = DialogResult.OK;
    }

    private void Zorunlu(Control kutu, bool dogru, string mesaj)
    {
        if (!dogru) _hatalar.SetError(kutu, mesaj);
    }
}
