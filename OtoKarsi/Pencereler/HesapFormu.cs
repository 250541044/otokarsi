using System.Data.Common;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Pencereler;

/// <summary>Giriş ve üyelik pencerelerinin ortak yanı: alanlar, hata gösterimi ve onay düğmesi.</summary>
public abstract class HesapFormu : XtraForm
{
    private const int Genislik = 440, AlanYuksekligi = 62;

    private readonly LayoutControl _duzen = new() { Dock = DockStyle.Fill, AllowCustomization = false };
    private readonly LabelControl _mesaj = new() { Text = " " };
    private readonly SimpleButton _tamam = new();
    private readonly DXErrorProvider _hatalar = new();
    private readonly List<LayoutControlItem> _alanlar = [];
    private int _sabitYukseklik;

    protected HesapFormu(string baslik, string dugme)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = baslik;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        _hatalar.ContainerControl = this;
        _duzen.Root.GroupBordersVisible = false;
        _mesaj.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        Tema.AnaDugme(_tamam, dugme);
        _tamam.Click += (_, _) => Onayla();
        AcceptButton = _tamam;
    }

    /// <summary>Alanları denetler ve hesabı döner. Bir alan hatalıysa Hata çağrılır, dönen değer kullanılmaz.</summary>
    protected abstract Hesap? HesabiAl();

    /// <summary>Kurucunun sonunda çağrılır: mesaj satırını ve düğmeyi ekler, pencereyi ölçülendirir.</summary>
    protected void Bitir(params Control[] altSatirlar)
    {
        Satir(_mesaj, 26);
        Satir(_tamam, 44);
        foreach (var satir in altSatirlar) Satir(satir, 32);
        _duzen.Root.AddItem(new EmptySpaceItem());
        Controls.Add(_duzen);
        ClientSize = new Size(Genislik, Yukseklik());
        ResumeLayout(false);
    }

    protected LayoutControlItem Alan(string etiket, BaseEdit kutu)
    {
        var alan = _duzen.Root.AddItem(etiket, kutu);
        alan.TextLocation = Locations.Top;
        _alanlar.Add(alan);
        return alan;
    }

    /// <summary>Etiketsiz satır: açıklama, seçim ya da düğme.</summary>
    protected void Satir(Control kutu, int yukseklik)
    {
        _duzen.Root.AddItem("", kutu).TextVisible = false;
        _sabitYukseklik += yukseklik;
    }

    /// <summary>Alanı gösterir ya da gizler, pencere boyunu buna göre değiştirir.</summary>
    protected void Goster(bool gorunsun, params LayoutControlItem[] alanlar)
    {
        foreach (var alan in alanlar) alan.Visibility = gorunsun ? LayoutVisibility.Always : LayoutVisibility.Never;
        // Pencere ekran ölçeğine göre büyütülmüş olabilir, yükseklik de aynı oranda büyür
        ClientSize = new Size(ClientSize.Width, Yukseklik() * ClientSize.Width / Genislik);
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
        _hatalar.SetError(kutu, mesaj);
        if (_mesaj.Text == " ") _mesaj.Text = mesaj; // düğmenin üstünde ilk hata yazar
    }

    protected void Tamamla(Hesap hesap)
    {
        Uygulama.HesapAyarla(hesap);
        DialogResult = DialogResult.OK;
    }

    private void Onayla()
    {
        _hatalar.ClearErrors();
        _mesaj.Text = " ";
        try
        {
            if (HesabiAl() is { } hesap && !_hatalar.HasErrors) Tamamla(hesap);
        }
        catch (HesapHatasi hata) { _mesaj.Text = hata.Message; }
        catch (Exception hata) when (hata is DbException or DbUpdateException) { _mesaj.Text = "Veritabanına ulaşılamadı, biraz sonra yeniden dene."; }
    }

    protected bool HataVar => _hatalar.HasErrors;

    private int Yukseklik() => 24 + _sabitYukseklik + AlanYuksekligi * _alanlar.Count(a => a.Visibility == LayoutVisibility.Always);
}
