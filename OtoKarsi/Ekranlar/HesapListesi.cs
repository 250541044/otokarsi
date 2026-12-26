using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using OtoKarsi.Pencereler;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetimdeki hesap tablolarının ortak yanı: tablo görünümü ve seçili hesaba yeni şifre verme.</summary>
public abstract class HesapListesi<T> : PanelControl where T : Hesap
{
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly PanelControl _serit = new() { Dock = DockStyle.Top, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 3, 0, 3) };
    private readonly SimpleButton _sifre = new() { Text = "Yeni şifre ver", Dock = DockStyle.Right, Width = 150, Enabled = false };

    protected HesapListesi(string bosYazisi)
    {
        BorderStyle = BorderStyles.NoBorder;
        Gorunum = new GridView(_tablo);
        _tablo.MainView = Gorunum;
        var g = Gorunum;
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.ShowIndicator = false;
        g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        g.OptionsBehavior.Editable = false;
        g.OptionsSelection.EnableAppearanceFocusedCell = false;
        g.OptionsMenu.EnableColumnMenu = false;
        g.OptionsCustomization.AllowFilter = false;
        g.FocusRectStyle = DrawFocusRectStyle.None;
        g.RowHeight = 40;
        g.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is DateTime tarih) e.DisplayText = tarih.ToLocalTime().ToString("d MMMM yyyy");
        };
        g.CustomDrawEmptyForeground += (_, e) =>
        {
            if (g.RowCount > 0) return;
            using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var firca = new SolidBrush(Tema.Renk("Metin3"));
            e.Graphics.DrawString(bosYazisi, e.Appearance.Font, firca, e.Bounds, bicim);
        };
        g.FocusedRowChanged += (_, _) => DugmeleriYenile();
        _sifre.Click += (_, _) => SifreVer();
        _serit.Controls.Add(_sifre);
        Controls.AddRange([_tablo, _serit]);
    }

    protected GridView Gorunum { get; }

    protected T? Secili => Gorunum.GetFocusedRow() as T;

    protected abstract List<T> Oku();

    public void Listele()
    {
        var seciliId = Secili?.Id;
        var hesaplar = Oku();
        _tablo.DataSource = hesaplar;
        Gorunum.FocusedRowHandle = Gorunum.GetRowHandle(Math.Max(0, hesaplar.FindIndex(h => h.Id == seciliId)));
        DugmeleriYenile();
    }

    protected GridColumn Sutun(string alan, string baslik) => Gorunum.Columns.AddVisible(alan, baslik);

    /// <summary>Şifre düğmesinin sağına düğme ekler.</summary>
    protected void DugmeEkle(SimpleButton dugme)
    {
        _serit.Controls.Add(new PanelControl { Dock = DockStyle.Right, Width = 8, BorderStyle = BorderStyles.NoBorder });
        _serit.Controls.Add(dugme);
    }

    protected virtual void DugmeleriYenile() => _sifre.Enabled = Secili is not null;

    private void SifreVer()
    {
        if (Secili is not { } hesap) return;
        using var form = new SifreVerForm(hesap);
        if (form.ShowDialog(FindForm()) != DialogResult.OK) return;
        XtraMessageBox.Show(FindForm(), $"{hesap.GorunenAd} artık yeni şifreyle girebilir. Şifreyi kendisine ilet, girince değiştirebilir.",
            "Yeni şifre", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
