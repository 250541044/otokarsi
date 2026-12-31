using DevExpress.Utils.Svg;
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

/// <summary>Seçili dilde ileti kutusu. Windows'un simgesi yerine otokarşı logosu görünür, köşesindeki rozet iletinin türünü söyler.</summary>
public static class Kutucuk
{
    private const string Bilgi = "<circle cx='50' cy='43.8' r='2'/><rect x='48.3' y='48' width='3.4' height='9' rx='1.2'/>";
    private const string Uyari = "<rect x='48.3' y='42' width='3.4' height='9.5' rx='1.2'/><circle cx='50' cy='56' r='2.1'/>";
    private const string Soru = "<path d='M45.6,46.8 A4.5,4.5 0 1 1 51.7,50.3 Q50,51 50,53' fill='none' stroke='#0A0A0A' stroke-width='3' stroke-linecap='round'/><circle cx='50' cy='57.6' r='1.9'/>";

    public static DialogResult Goster(IWin32Window? sahip, string yazi, string baslik, MessageBoxButtons dugmeler, MessageBoxIcon simge, MessageBoxDefaultButton ilk = MessageBoxDefaultButton.Button1)
    {
        var ileti = new XtraMessageBoxArgs
        {
            Owner = sahip, Text = Dil.Cevir(yazi), Caption = Dil.Cevir(baslik), DefaultButtonIndex = ilk == MessageBoxDefaultButton.Button2 ? 1 : 0,
            Buttons = dugmeler == MessageBoxButtons.YesNo ? [DialogResult.Yes, DialogResult.No] : [DialogResult.OK]
        };
        ileti.ImageOptions.SvgImage = Logo(simge);
        ileti.ImageOptions.SvgImageSize = new Size(56, 56);
        return XtraMessageBox.Show(ileti);
    }

    /// <summary>Uyarı ve hatada rozet kırmızı, öbürlerinde beyazdır.</summary>
    internal static SvgImage Logo(MessageBoxIcon simge)
    {
        var (renk, isaret) = simge switch
        {
            MessageBoxIcon.Warning or MessageBoxIcon.Error => ("#E5806A", Uyari),
            MessageBoxIcon.Question => ("#F5F1E8", Soru),
            MessageBoxIcon.None => ("", ""),
            _ => ("#F5F1E8", Bilgi)
        };
        var rozet = isaret == "" ? "" : $"<circle cx='50' cy='50' r='14.5' fill='{renk}' stroke='#0A0A0A' stroke-width='2.5'/><g fill='#0A0A0A'>{isaret}</g>";
        var svg = $"""
            <svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 66 66'>
            <rect width='60' height='60' rx='14' fill='#D4AF37'/><path d='M13,52 L47,52 L33.2,11 L26.8,11 Z' fill='#0A0A0A'/>
            <path d='M29.2,17 h1.6 v5 h-1.6 Z M28.9,27 h2.2 v7 h-2.2 Z M28.5,39 h3 v9 h-3 Z' fill='#D4AF37'/>
            {rozet}</svg>
            """;
        using var akis = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(svg));
        return SvgImage.FromStream(akis);
    }
}
