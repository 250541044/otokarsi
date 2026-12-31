using System.Data.Common;
using System.Windows.Forms.Integration;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using Microsoft.EntityFrameworkCore;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Pencereler;

/// <summary>Giriş, üyelik ve şifre pencerelerinin ortak yanı: otokarşı görünümü, hesap türü seçimi, alanlar ve hata gösterimi.</summary>
public abstract class HesapFormu : OtoForm
{
    private const int PanelGenisligi = 340, FormGenisligi = 480, AlanYuksekligi = 64;

    private readonly HesapPaneli _panel = new();
    private readonly HesapBasligi _ust;

    private readonly LayoutControl _duzen = new() { Dock = DockStyle.Fill, AllowCustomization = false };
    private readonly LabelControl _mesaj = new() { Text = " " };
    private readonly SimpleButton _tamam = new();
    private readonly DXErrorProvider _hatalar = new();

    protected HesapFormu(string baslik, string dugme, params HesapTuru[] turler)
    {
        _ust = new HesapBasligi(baslik, turler);
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = baslik;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        _hatalar.ContainerControl = this;
        _duzen.Root.GroupBordersVisible = false;
        _duzen.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(28, 28, 4, 12);
        _mesaj.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        Tema.AnaDugme(_tamam, dugme);
        _tamam.Click += (_, _) => Onayla();
        AcceptButton = _tamam;
        _ust.TurSecildi += TurDegisti;
    }

    protected HesapTuru Tur => _ust.Secili;

    protected string DugmeYazisi { set => _tamam.Text = value; }

    /// <summary>Hesap türü seçilince çağrılır; türe göre değişen alanlar burada gösterilir.</summary>
    protected virtual void TurDegisti() => _panel.Goster(Tur);

    protected void Aciklama(string metin) => _ust.AciklamaYaz(metin);

    /// <summary>Alanları denetler ve hesabı döner. Bir alan hatalıysa Hata çağrılır, dönen değer kullanılmaz.</summary>
    protected abstract Hesap? HesabiAl();

    /// <summary>Kurucunun sonunda çağrılır: mesaj satırını ve düğmeyi ekler, pencereyi en çok alanı olan türe göre ölçülendirir.</summary>
    protected void Bitir(HesapTuru ilkTur, int enCokAlan, int ustYukseklik = 184)
    {
        Satir(_mesaj);
        var onay = Satir(_tamam);
        onay.SizeConstraintsType = SizeConstraintsType.Custom;
        onay.MinSize = new Size(60, 48);
        onay.MaxSize = new Size(0, 48);
        AltSatirlar();
        _duzen.Root.AddItem(new EmptySpaceItem());
        Controls.Add(_duzen);
        Controls.Add(new ElementHost { Dock = DockStyle.Top, Height = ustYukseklik, Child = _ust, TabIndex = 0 });
        Controls.Add(new ElementHost { Dock = DockStyle.Left, Width = PanelGenisligi, Child = _panel, TabStop = false });
        ClientSize = new Size(PanelGenisligi + FormGenisligi, Math.Max(500, ustYukseklik + 134 + AlanYuksekligi * enCokAlan));
        ResumeLayout(false);
        _ust.Sec(ilkTur);
        TurDegisti();
    }

    /// <summary>Düğmenin altına satır ekleyen pencere bunu değiştirir.</summary>
    protected virtual void AltSatirlar() { }

    protected LayoutControlItem Alan(string etiket, BaseEdit kutu)
    {
        kutu.Properties.Appearance.Font = new Font("Segoe UI", 11F);
        var alan = _duzen.Root.AddItem(etiket, kutu);
        alan.TextLocation = Locations.Top;
        return alan;
    }

    /// <summary>Etiketsiz satır: mesaj ya da düğme.</summary>
    protected LayoutControlItem Satir(Control kutu)
    {
        var satir = _duzen.Root.AddItem("", kutu);
        satir.TextVisible = false;
        return satir;
    }

    protected static void Goster(bool gorunsun, params LayoutControlItem[] alanlar)
    {
        foreach (var alan in alanlar) alan.Visibility = gorunsun ? LayoutVisibility.Always : LayoutVisibility.Never;
    }

    protected static TextEdit SifreKutusu()
    {
        var kutu = new TextEdit();
        kutu.Properties.UseSystemPasswordChar = true;
        return kutu;
    }

    protected void Dolu(BaseEdit kutu, string mesaj)
    {
        if (kutu.Text.Trim() == "") Hata(kutu, mesaj);
    }

    protected void YeniSifre(TextEdit sifre, TextEdit tekrar)
    {
        if (sifre.Text.Length < Hesap.EnKisaSifre) Hata(sifre, $"Şifre en az {Hesap.EnKisaSifre} karakter olmalı.");
        else if (tekrar.Text != sifre.Text) Hata(tekrar, "Şifreler aynı değil.");
    }

    protected void Hata(Control kutu, string mesaj)
    {
        _hatalar.SetError(kutu, Dil.Cevir(mesaj));
        if (_mesaj.Text == " ") _mesaj.Text = mesaj; // düğmenin üstünde ilk hata yazar
    }

    /// <summary>Düğmenin üstündeki satıra yazar. Boş metin satırı temizler.</summary>
    protected void Bilgi(string metin) => _mesaj.Text = metin == "" ? " " : metin;

    /// <summary>İşlem bitince çağrılır: hesap giriş yapmış olur ve pencere kapanır.</summary>
    protected virtual void Tamamla(Hesap hesap)
    {
        Uygulama.HesapAyarla(hesap);
        DialogResult = DialogResult.OK;
    }

    protected void HatalariTemizle()
    {
        _hatalar.ClearErrors();
        _mesaj.Text = " ";
    }

    private void Onayla()
    {
        HatalariTemizle();
        try
        {
            if (HesabiAl() is { } hesap && !_hatalar.HasErrors) Tamamla(hesap);
        }
        catch (KayitHatasi hata) { _mesaj.Text = hata.Message; }
        catch (Exception hata) when (hata is DbException or DbUpdateException) { _mesaj.Text = "Veritabanına ulaşılamadı, biraz sonra yeniden dene."; }
    }

    protected bool HataVar => _hatalar.HasErrors;
}
