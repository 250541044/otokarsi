using DevExpress.Utils;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using OtoKarsi.Veri;

namespace OtoKarsi.Ekranlar;

/// <summary>Arama ve yönetim ekranlarının ortak araç tablosu.</summary>
public class AracTablosu : GridControl
{
    public GridView Gorunum { get; }

    public AracTablosu()
    {
        Gorunum = new GridView(this);
        MainView = Gorunum;

        var resim = new RepositoryItemPictureEdit { SizeMode = PictureSizeMode.Clip, NullText = " " };
        RepositoryItems.Add(resim);

        var foto = Kolon("Foto", "Foto", 112);
        foto.UnboundDataType = typeof(Image);
        foto.ColumnEdit = resim;
        foto.OptionsColumn.AllowSort = DefaultBoolean.False;
        foto.OptionsColumn.FixedWidth = true;
        Kolon(nameof(Arac.Marka), "Marka", 105);
        Kolon(nameof(Arac.Model), "Model", 140);
        Kolon(nameof(Arac.Kasa), "Kasa", 95);
        Kolon(nameof(Arac.YakitMetni), "Yakıt", 125);
        SayiKolonu(nameof(Arac.Fiyat), "Araç değeri", 115, "₺ {0:N0}");
        SayiKolonu(nameof(Arac.Beygir), "Beygir", 80, "{0:N0} hp");
        SayiKolonu(nameof(Arac.SifirYuz), "0-100", 75, "{0:N1} sn");
        SayiKolonu(nameof(Arac.Menzil), "Menzil", 80, "{0:N0} km");

        var g = Gorunum;
        g.OptionsDetail.EnableMasterViewMode = false;
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.ShowIndicator = false;
        g.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        g.OptionsBehavior.Editable = false;
        g.OptionsSelection.EnableAppearanceFocusedCell = false;
        g.OptionsMenu.EnableColumnMenu = false;
        g.OptionsCustomization.AllowFilter = false;
        g.FocusRectStyle = DrawFocusRectStyle.None;
        g.RowHeight = 62;

        g.CustomUnboundColumnData += (_, e) =>
        {
            if (e.IsGetData && e.Row is Arac a) e.Value = Resimler.Kucuk(a, LogicalToDeviceUnits(96), LogicalToDeviceUnits(54));
        };
        // Elektrikli olmayan araçta menzil yerine çizgi göster
        g.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(Arac.Menzil) && e.Value is 0) e.DisplayText = "–";
        };
    }

    /// <summary>Tablo daralınca önce daha az önemli sütunlar gizlenir; hepsi ayrıntı panelinde zaten yazar.</summary>
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Gorunum is null || Width == 0) return;
        var genislik = Width * 96 / DeviceDpi;
        (string Alan, int EnAz)[] kurallar =
        [
            (nameof(Arac.Beygir), 420), (nameof(Arac.SifirYuz), 500), (nameof(Arac.YakitMetni), 640), (nameof(Arac.Kasa), 740), (nameof(Arac.Menzil), 820)
        ];
        var sira = 0;
        foreach (GridColumn kolon in Gorunum.Columns)
        {
            var kural = kurallar.FirstOrDefault(k => k.Alan == kolon.FieldName);
            kolon.VisibleIndex = genislik >= kural.EnAz ? sira++ : -1;
        }
    }

    public Arac? Secili => Gorunum.GetFocusedRow() as Arac;

    /// <summary>Listeyi gösterir; daha önce seçili olan araç hâlâ listedeyse onu seçili tutar.</summary>
    public void Goster(List<Arac> araclar)
    {
        var seciliId = Secili?.Id;
        Gorunum.ClearSorting(); // başlığa tıklanarak yapılan sıralama yeni listenin sırasını bozmasın
        DataSource = araclar;
        var yer = araclar.FindIndex(a => a.Id == seciliId);
        Gorunum.FocusedRowHandle = Gorunum.GetRowHandle(Math.Max(0, yer));
    }

    private GridColumn Kolon(string alan, string baslik, int genislik)
    {
        var k = Gorunum.Columns.AddVisible(alan, baslik);
        k.Width = genislik;
        return k;
    }

    private void SayiKolonu(string alan, string baslik, int genislik, string bicim)
    {
        var k = Kolon(alan, baslik, genislik);
        k.DisplayFormat.FormatType = FormatType.Numeric;
        k.DisplayFormat.FormatString = bicim;
        k.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        k.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
    }
}
