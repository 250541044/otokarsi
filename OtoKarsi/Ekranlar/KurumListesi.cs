using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace OtoKarsi.Ekranlar;

/// <summary>Kurum başvuruları: yönetici onaylar ya da onayı kaldırır.</summary>
public class KurumListesi : PanelControl
{
    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly SimpleButton _onayla = new() { Dock = DockStyle.Right, Width = 170, Enabled = false };

    public KurumListesi()
    {
        BorderStyle = BorderStyles.NoBorder;
        _gorunum = new GridView(_tablo);
        _tablo.MainView = _gorunum;
        var g = _gorunum;
        g.Columns.AddVisible(nameof(KurumHesabi.Unvan), "Kurum adı");
        g.Columns.AddVisible(nameof(KurumHesabi.KurumTuruAdi), "Tür");
        g.Columns.AddVisible(nameof(KurumHesabi.Telefon), "Telefon");
        g.Columns.AddVisible(nameof(KurumHesabi.Sehir), "Şehir");
        g.Columns.AddVisible(nameof(KurumHesabi.KayitTarihi), "Başvuru tarihi");
        g.Columns.AddVisible(nameof(KurumHesabi.Onayli), "Durum");
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.ShowIndicator = false;
        g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        g.OptionsBehavior.Editable = false;
        g.OptionsSelection.EnableAppearanceFocusedCell = false;
        g.OptionsMenu.EnableColumnMenu = false;
        g.OptionsCustomization.AllowFilter = false;
        g.FocusRectStyle = DrawFocusRectStyle.None;
        g.RowHeight = 40;
        // Onay kutusu yerine yazı göster
        g.Columns[nameof(KurumHesabi.Onayli)].ColumnEdit = new DevExpress.XtraEditors.Repository.RepositoryItemTextEdit();
        g.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(KurumHesabi.Onayli)) e.DisplayText = e.Value is true ? "Onaylı" : "Onay bekliyor";
            else if (e.Value is DateTime tarih) e.DisplayText = tarih.ToLocalTime().ToString("d MMMM yyyy");
        };
        g.CustomDrawEmptyForeground += (_, e) =>
        {
            if (g.RowCount > 0) return;
            using var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var firca = new SolidBrush(Tema.Renk("Metin3"));
            e.Graphics.DrawString("Henüz kurum başvurusu yok.", e.Appearance.Font, firca, e.Bounds, bicim);
        };
        g.FocusedRowChanged += (_, _) => DugmeyiYenile();
        _onayla.Click += (_, _) => OnayiDegistir();

        var serit = new PanelControl { Dock = DockStyle.Top, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 3, 0, 3) };
        serit.Controls.Add(_onayla);
        Controls.AddRange([_tablo, serit]);
    }

    /// <summary>Onay bekleyen kurum sayısı değişince haber verir.</summary>
    public event Action<int>? BekleyenDegisti;

    public void Listele()
    {
        var seciliId = Secili?.Id;
        var kurumlar = Uygulama.Db.Hesaplar.Kurumlar();
        _tablo.DataSource = kurumlar;
        _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(Math.Max(0, kurumlar.FindIndex(k => k.Id == seciliId)));
        DugmeyiYenile();
        BekleyenDegisti?.Invoke(kurumlar.Count(k => !k.Onayli));
    }

    private KurumHesabi? Secili => _gorunum.GetFocusedRow() as KurumHesabi;

    private void OnayiDegistir()
    {
        if (Secili is not { } kurum) return;
        Uygulama.Db.Hesaplar.KurumOnayla(kurum.Id, !kurum.Onayli);
        Listele();
    }

    private void DugmeyiYenile()
    {
        _onayla.Enabled = Secili is not null;
        Tema.AnaDugme(_onayla, Secili?.Onayli == true ? "Onayı kaldır" : "Kurumu onayla");
    }
}
