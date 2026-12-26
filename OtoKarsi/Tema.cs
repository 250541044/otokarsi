using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Vitrin;

namespace OtoKarsi;

/// <summary>Siyah-altın gece ve krem-altın gündüz teması (DevExpress WXI görünümü üzerine kendi renklerimiz).</summary>
public static class Tema
{
    public static readonly Color Altin = ColorTranslator.FromHtml("#D4AF37");
    public static readonly Color AltinAcik = ColorTranslator.FromHtml("#E6C45C"), AltinKoyu = ColorTranslator.FromHtml("#B8962E");
    /// <summary>Altın zeminin üstündeki yazı.</summary>
    public static readonly Color AltinUstu = ColorTranslator.FromHtml("#0A0A0A");
    public static bool Gece => Renkler.Gece;

    /// <summary>Yazı kutularının zemini.</summary>
    public static Color KutuRengi => ColorTranslator.FromHtml((Gece ? GeceRenkleri : GunduzRenkleri)["Edit Background 0"]);

    /// <summary>Tasarımın adıyla bilinen rengi: Zemin, Yuzey, Metin3 ...</summary>
    public static Color Renk(string ad) => ColorTranslator.FromHtml(Renkler.Kod(ad));

    /// <summary>Zemin üstünde okunaklı altın yazı rengi (gündüz daha koyu).</summary>
    public static Color AltinYazi => Renk("VurguYazi");

    /// <summary>1400 birimden geniş ekranda içerik ortalanır; üst menü de aynı genişliktedir.</summary>
    public static int KenarBoslugu(Control ekran) =>
        Math.Max(ekran.LogicalToDeviceUnits(32), (ekran.Width - ekran.LogicalToDeviceUnits(1400)) / 2);

    private static readonly Dictionary<string, string> GeceRenkleri = new()
    {
        ["Background 200"] = "#1C1C1C", ["Background 100"] = "#141414", ["Background 0"] = "#0A0A0A",
        ["Background -100"] = "#1E1E1E", ["Background -200"] = "#2C2C2C",
        ["Foreground 100"] = "#F5F1E8", ["Foreground 50"] = "#ABA79E", ["Foreground 25"] = "#6B6860",
        ["Edit Background 0"] = "#161616", ["Edit Background -50"] = "#141414", ["Edit Background -100"] = "#26220F",
        ["Edit Background -200"] = "#3A3214", ["Edit Background -300"] = "#242424",
        ["Edit Foreground 100"] = "#F5F1E8", ["Edit Foreground 50"] = "#ABA79E", ["Edit Foreground 25"] = "#6B6860",
        ["Line 100"] = "#5A564C", ["Line 50"] = "#33312B", ["Line 25"] = "#242424",
        ["Line Gradient 100"] = "#3D3D3D", ["Line Gradient 50"] = "#2C2C2C",
        ["Secondary Background 0"] = "#141414", ["Secondary Background -100"] = "#1E1E1E", ["Secondary Background -200"] = "#2C2C2C",
        ["Secondary Foreground 100"] = "#F5F1E8", ["Secondary Foreground 25"] = "#6B6860",
    };

    private static readonly Dictionary<string, string> GunduzRenkleri = new()
    {
        ["Background 200"] = "#FFFFFF", ["Background 100"] = "#FFFDF8", ["Background 0"] = "#FAF6EC",
        ["Background -100"] = "#F3ECDC", ["Background -200"] = "#ECE3D0",
        ["Foreground 100"] = "#1A1712", ["Foreground 50"] = "#5E5646", ["Foreground 25"] = "#BDB197",
        ["Edit Background 0"] = "#FFFFFF", ["Edit Background -50"] = "#FAF6EC", ["Edit Background -100"] = "#FBF3DA",
        ["Edit Background -200"] = "#F5E6B3", ["Edit Background -300"] = "#ECE3D0",
        ["Edit Foreground 100"] = "#1A1712", ["Edit Foreground 50"] = "#5E5646", ["Edit Foreground 25"] = "#BDB197",
        ["Line 100"] = "#A89A78", ["Line 50"] = "#DDD1B8", ["Line 25"] = "#ECE3D0",
        ["Line Gradient 100"] = "#CDBF9F", ["Line Gradient 50"] = "#DDD1B8",
        ["Secondary Background 0"] = "#FAF6EC", ["Secondary Background -100"] = "#F3ECDC", ["Secondary Background -200"] = "#ECE3D0",
        ["Secondary Foreground 100"] = "#1A1712", ["Secondary Foreground 25"] = "#BDB197",
    };

    private static readonly Dictionary<string, string> AltinRenkleri = new()
    {
        ["Primary Background 100"] = "#E6C45C", ["Primary Background 0"] = "#D4AF37", ["Primary Background -100"] = "#C29E2C",
        ["Primary Background -200"] = "#B8962E", ["Primary Foreground 100"] = "#0A0A0A", ["Primary Foreground 25"] = "#6B5A1E",
    };

    public static void Uygula(bool gece)
    {
        VitrinTema.Uygula(gece);
        var gorunum = UserLookAndFeel.Default;
        gorunum.SetSkinStyle("WXI", gece ? "Darkness" : Skin.DefaultSkinPaletteName);

        PaletiKoy();
        Koseler.TemayaIsle(gorunum);
        LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
    }

    /// <summary>Harita bileşeni pencereye eklenirken paletimizi siler ve kutular beyaza döner. Silinmişse geri koyar.</summary>
    public static void PaletiKoru()
    {
        if (Palet.CustomPalette is null) PaletiKoy();
    }

    private static SvgPalette Palet => CommonSkins.GetSkin(UserLookAndFeel.Default).SvgPalettes[Skin.DefaultSkinPaletteName];

    private static void PaletiKoy()
    {
        // Etkin palet her zaman bu anahtarın altındadır; CustomPalette onun renklerini değiştirir
        var asil = Palet;
        var zemin = Gece ? GeceRenkleri : GunduzRenkleri;
        var bizim = new SvgPalette();
        foreach (var renk in asil.Colors)
        {
            var yeni = AltinRenkleri.GetValueOrDefault(renk.Name) ?? zemin.GetValueOrDefault(renk.Name);
            bizim.Colors.Add(new SvgColor(renk.Name, yeni is null ? renk.Value : ColorTranslator.FromHtml(yeni)));
        }
        asil.CustomPalette = bizim;
    }

    /// <summary>Penceredeki asıl işi yapan düğme: altın zemin, siyah yazı.</summary>
    public static void AnaDugme(SimpleButton dugme, string yazi)
    {
        if (dugme.ButtonStyle != BorderStyles.NoBorder) Koseler.AltinCiz(dugme); // yazısı sonradan değişen düğme bir kez hazırlanır
        dugme.ButtonStyle = BorderStyles.NoBorder;
        dugme.Text = yazi;
    }

    public static void Degistir()
    {
        Uygula(!Gece);
        Uygulama.Yerel.Ayarlar.Yaz("tema", Gece ? "gece" : "gunduz");
    }
}
