using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace OtoKarsi.Ekranlar;

/// <summary>Panellerdeki tabloların ortak yanı: görünüm, boş yazısı, düğme şeridi ve yenilenince seçimin korunması.</summary>
public abstract class KayitListesi<T> : PanelControl where T : class
{
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly PanelControl _serit = new() { Dock = DockStyle.Top, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 3, 0, 3) };

    protected KayitListesi(string bosYazisi)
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
            e.Graphics.DrawString(Dil.Cevir(bosYazisi), e.Appearance.Font, firca, e.Bounds, bicim);
        };
        g.FocusedRowChanged += (_, _) => DugmeleriYenile();
        g.RowClick += (_, e) => { if (e.Clicks == 2 && Secili is { } kayit) CiftTiklandi(kayit); };
        Controls.AddRange([_tablo, _serit]);
    }

    protected GridView Gorunum { get; }

    protected T? Secili => Gorunum.GetFocusedRow() as T;

    protected abstract int Kimlik(T kayit);
    protected abstract List<T> Oku();
    protected abstract void DugmeleriYenile();
    protected virtual void CiftTiklandi(T kayit) { }

    public void Listele()
    {
        var secili = Secili is { } s ? Kimlik(s) : 0;
        var kayitlar = Oku();
        _tablo.DataSource = kayitlar;
        Gorunum.FocusedRowHandle = Gorunum.GetRowHandle(Math.Max(0, kayitlar.FindIndex(k => Kimlik(k) == secili)));
        DugmeleriYenile();
    }

    protected GridColumn Sutun(string alan, string baslik, int genislik = 0)
    {
        var sutun = Gorunum.Columns.AddVisible(alan, baslik);
        if (genislik > 0) sutun.Width = genislik;
        return sutun;
    }

    /// <summary>Düğmeler sağdan sola eklenir.</summary>
    protected SimpleButton Dugme(string yazi, int genislik, Action is_)
    {
        var dugme = new SimpleButton { Text = yazi, Dock = DockStyle.Right, Width = genislik };
        dugme.Click += (_, _) => Dene(is_);
        if (_serit.Controls.Count > 0) Ekle(new PanelControl { Dock = DockStyle.Right, Width = 8, BorderStyle = BorderStyles.NoBorder });
        Ekle(dugme);
        return dugme;

        void Ekle(Control denetim)
        {
            _serit.Controls.Add(denetim);
            denetim.BringToFront(); // sonra eklenen solda kalır
        }
    }

    /// <summary>İşi yapar; kurala uymuyorsa nedenini gösterir.</summary>
    protected void Dene(Action is_)
    {
        try { is_(); }
        catch (KayitHatasi hata) { Kutucuk.Goster(FindForm(), hata.Message, "otokarşı", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }

    protected bool Sor(string soru, string baslik) =>
        Kutucuk.Goster(FindForm(), soru, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
}
