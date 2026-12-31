using System.Runtime.CompilerServices;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;

namespace OtoKarsi;

/// <summary>
/// İngilizce seçiliyken pencerelerdeki yazıları çevirir. Kutuların içindeki değerler Türkçe kalır, yalnızca görünen yazı değişir;
/// böylece veritabanındaki kayıtlar iki dilde de aynıdır.
/// </summary>
public static class Ceviri
{
    // Kullanıcının yazdığı sütunlar çevrilmez
    private static readonly HashSet<string> Yazilanlar = ["Yorum", "Unvan", "AdSoyad", "KullaniciAdi", "Yazan", "KurumAdi", "MusteriAdi", "Marka", "Model", "TamAd"];
    private static readonly ConditionalWeakTable<object, object> Baglananlar = [];

    /// <summary>Denetimi, içindekileri ve sonradan eklenecekleri çevirir.</summary>
    public static void Bagla(Control denetim)
    {
        if (!Dil.Ingilizce || !Baglananlar.TryAdd(denetim, denetim)) return;
        if (denetim is BaseControl { ToolTip: { Length: > 0 } ipucu } ipuclu) ipuclu.ToolTip = Dil.Cevir(ipucu);
        switch (denetim)
        {
            case BaseEdit kutu:
                Kutu(kutu);
                return;
            case GridControl tablo:
                foreach (var gorunum in tablo.ViewCollection.OfType<GridView>()) Tablo(gorunum);
                return;
            case LayoutControl duzen:
                foreach (var oge in duzen.Items.OfType<BaseLayoutItem>()) Oge(oge);
                duzen.ItemAdded += (_, _) => { foreach (var oge in duzen.Items.OfType<BaseLayoutItem>()) Oge(oge); };
                break;
            case LabelControl or SimpleButton or CheckButton or XtraTabPage or Form:
                Yazi(denetim);
                break;
        }
        foreach (Control ic in denetim.Controls) Bagla(ic);
        denetim.ControlAdded += (_, e) => { if (e.Control is { } yeni) Bagla(yeni); };
    }

    private static void Yazi(Control denetim)
    {
        denetim.TextChanged += (_, _) => Cevir();
        Cevir();

        void Cevir()
        {
            var yeni = Dil.Cevir(denetim.Text);
            if (yeni != denetim.Text) denetim.Text = yeni;
        }
    }

    private static void Oge(BaseLayoutItem oge)
    {
        if (!Baglananlar.TryAdd(oge, oge)) return;
        oge.TextChanged += (_, _) => Cevir();
        Cevir();

        void Cevir()
        {
            var yeni = Dil.Cevir(oge.Text);
            if (yeni != oge.Text) oge.Text = yeni;
        }
    }

    private static void Kutu(BaseEdit kutu)
    {
        var p = kutu.Properties;
        if (p.NullText is { Length: > 1 }) p.NullText = Dil.Cevir(p.NullText);
        if (p is RepositoryItemTextEdit { NullValuePrompt.Length: > 0 } metin) metin.NullValuePrompt = Dil.Cevir(metin.NullValuePrompt);
        switch (p)
        {
            case RepositoryItemCheckEdit:
                Yazi(kutu);
                break;
            case RepositoryItemToggleSwitch dugme:
                (dugme.OnText, dugme.OffText) = (Dil.Cevir(dugme.OnText), Dil.Cevir(dugme.OffText));
                break;
            case RepositoryItemRadioGroup secenekler:
                foreach (RadioGroupItem secenek in secenekler.Items) secenek.Description = Dil.Cevir(secenek.Description);
                break;
            case RepositoryItemSpinEdit sayi:
                sayi.DisplayFormat.FormatString = Dil.Cevir(sayi.DisplayFormat.FormatString);
                break;
            // Elle yazılabilen kutularda yazı değerin kendisidir, çevrilirse kayda İngilizcesi geçer
            case RepositoryItemComboBox { TextEditStyle: TextEditStyles.DisableTextEditor } liste:
                Secenekler(liste);
                break;
            case RepositoryItemSearchLookUpEdit { PopupView: GridView tablo }:
                Tablo(tablo);
                break;
        }
    }

    /// <summary>Listeden seçilen kutuda seçenekleri ve seçili yazıyı çevirir, değer Türkçe kalır.</summary>
    public static void Secenekler(RepositoryItemComboBox liste)
    {
        if (!Dil.Ingilizce || !Baglananlar.TryAdd(liste, liste)) return;
        liste.CustomItemDisplayText += (_, e) => e.DisplayText = Dil.Cevir(e.DisplayText);
        liste.CustomDisplayText += (_, e) => e.DisplayText = Dil.Cevir(e.DisplayText);
    }

    private static void Tablo(GridView tablo)
    {
        if (!Baglananlar.TryAdd(tablo, tablo)) return;
        foreach (GridColumn sutun in tablo.Columns) sutun.Caption = Dil.Cevir(sutun.Caption);
        tablo.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column is not null && !Yazilanlar.Contains(e.Column.FieldName) && e.DisplayText is { Length: > 0 } yazi) e.DisplayText = Dil.Cevir(yazi);
        };
    }
}

/// <summary>Programın bütün pencereleri: açılırken seçili dile çevrilir.</summary>
public abstract class OtoForm : XtraForm
{
    protected override void OnLoad(EventArgs e)
    {
        Ceviri.Bagla(this);
        base.OnLoad(e);
    }
}

/// <summary>Seçili dilde ileti kutusu.</summary>
public static class Kutucuk
{
    public static DialogResult Goster(IWin32Window? sahip, string yazi, string baslik, MessageBoxButtons dugmeler, MessageBoxIcon simge, MessageBoxDefaultButton ilk = MessageBoxDefaultButton.Button1) =>
        XtraMessageBox.Show(sahip, Dil.Cevir(yazi), Dil.Cevir(baslik), dugmeler, simge, ilk);
}
