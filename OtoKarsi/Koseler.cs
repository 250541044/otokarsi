using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoKarsi;

/// <summary>Programdaki kutu, düğme ve fotoğrafların yuvarlak köşeleri.</summary>
public static class Koseler
{
    private const int Yaricap = 15; // 30 birimlik kutunun yanları tam yuvarlak olur

    /// <summary>
    /// Hazır görünümün kutuları küçük SVG çizimleriyle boyanır ve köşeleri 4 birimdir.
    /// Aynı çizimlerin daha yuvarlağı konur; renkler st00, st10 gibi etiketlerden geldiği için tema çalışmaya devam eder.
    /// </summary>
    public static void TemayaIsle(UserLookAndFeel gorunum)
    {
        var kutular = EditorsSkins.GetSkin(gorunum);
        foreach (var ad in new[] { "TextEdit", "MemoEdit" })
            Degistir(kutular[ad], (0, Kutu(1)), (2, Kutu(1.5, "st2")), (4, Kutu(1.5, "st2")));
        foreach (var ad in new[] { "EditorButton", "ComboButton", "SpinUp", "SpinDown" })
            Degistir(kutular[ad], (0, Svg(Dolgu("st0", 0, 0, 32, 32, 8))));

        var ortak = CommonSkins.GetSkin(gorunum);
        Degistir(ortak["Button"], (0, Kutu(1)), (4, Kutu(2)), (6, Kutu(2)), (7, Kutu(1)), (8, Kutu(2)));
        Degistir(ortak["GroupPanel"], (0, Kutu(1)));
        // Bölüm başlığı üst yarıyı, bölümün gövdesi alt yarıyı çizer; öbür köşeler çizimin dışında kalır
        Degistir(ortak["GroupPanelCaptionTop"], (0, Svg("""<rect x="0" y="0" width="32" height="32" class="st0" tag="st00"/>""",
            Dolgu("st1", 0, 0, 32, 60, Yaricap), Cizgi("st2", 0, 0, 32, 60, Yaricap, 1))));
        Degistir(ortak["GroupPanelTop"], (0, Svg(Dolgu("st0", 0, -28, 32, 60, Yaricap), Cizgi("st1", 0, -28, 32, 60, Yaricap, 1))));
    }

    /// <summary>Fotoğrafın köşelerini yuvarlar.</summary>
    public static void Yuvarla(PictureEdit foto, int yaricap = 32)
    {
        foto.Properties.OptionsMask.MaskType = PictureEditMaskType.RoundedRect;
        foto.Properties.OptionsMask.RectCornerRadius = yaricap;
    }

    /// <summary>Zeminini kendimizin boyadığı yuvarlak panel. Çerçeve rengi boşsa çerçeve çizilmez.</summary>
    public static void Yuvarla(PanelControl panel, Func<Color> zemin, Func<Color>? cerceve = null, int yaricap = 16)
    {
        panel.Paint += (_, e) => Ciz(e.Graphics, panel, zemin(), cerceve?.Invoke(), yaricap);
        panel.SizeChanged += (_, _) => panel.Invalidate();
    }

    /// <summary>Düğmeyi altın renkli ve yuvarlak çizer. Hazır biçim yazı rengini kendisi seçip beyaz yaptığı için çizim bizdedir.</summary>
    public static void AltinCiz(SimpleButton dugme)
    {
        dugme.Paint += (_, e) =>
        {
            var ustunde = dugme.ClientRectangle.Contains(dugme.PointToClient(Control.MousePosition));
            var renk = !dugme.Enabled ? Tema.Renk("Yuzey3")
                : ustunde && Control.MouseButtons == MouseButtons.Left ? Tema.AltinKoyu
                : ustunde ? Tema.AltinAcik : Tema.Altin;
            Ciz(e.Graphics, dugme, renk, dugme.Focused ? Tema.Renk("Metin") : null, Yaricap);
            TextRenderer.DrawText(e.Graphics, dugme.Text, dugme.Font, dugme.ClientRectangle, dugme.Enabled ? Tema.AltinUstu : Tema.Renk("Metin3"),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        dugme.TextChanged += (_, _) => dugme.Invalidate();
    }

    private static void Ciz(Graphics g, Control kutu, Color zemin, Color? cerceve, int yaricap)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(kutu.Parent?.BackColor ?? zemin);
        var alan = new RectangleF(0, 0, kutu.ClientSize.Width, kutu.ClientSize.Height);
        var r = (float)kutu.LogicalToDeviceUnits(yaricap);
        if (cerceve is { } renk)
        {
            using var dis = Yol(alan, r);
            using var disFirca = new SolidBrush(renk);
            g.FillPath(disFirca, dis);
            var kalinlik = kutu.LogicalToDeviceUnits(2);
            alan.Inflate(-kalinlik, -kalinlik);
            r -= kalinlik;
        }
        using var yol = Yol(alan, r);
        using var firca = new SolidBrush(zemin);
        g.FillPath(firca, yol);
        g.PixelOffsetMode = PixelOffsetMode.Default;
    }

    private static GraphicsPath Yol(RectangleF alan, float r)
    {
        var cap = Math.Max(1, Math.Min(2 * r, Math.Min(alan.Width, alan.Height)));
        var yol = new GraphicsPath();
        yol.AddArc(alan.X, alan.Y, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Y, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.X, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    // ---------- Tema çizimleri ----------

    private static void Degistir(SkinElement parca, params (int Sira, string Cizim)[] cizimler)
    {
        var resim = parca.Image;
        _ = resim.Image; // çizimler ilk kullanımda yüklenir; önce yüklensin ki bizimkilerin üstüne yazılmasın
        foreach (var (sira, cizim) in cizimler)
        {
            using var akis = new MemoryStream(Encoding.UTF8.GetBytes(cizim));
            var bizim = SvgBitmap.FromStream(akis);
            foreach (var anahtar in resim.SvgImages.Keys.Where(k => k.Index == sira).ToList()) resim.SvgImages[anahtar] = bizim;
        }
        resim.SizingMargins.All = Yaricap; // köşeler esnetilmeden çizilir
        resim.ResetRenderedImage();
    }

    private static string Kutu(double kalinlik, string cizgi = "st1") =>
        Svg(Dolgu("st0", 0, 0, 32, 32, Yaricap), Cizgi(cizgi, 0, 0, 32, 32, Yaricap, kalinlik));

    private static string Svg(params string[] parcalar) => $$"""
        <svg viewBox="0 0 32 32" xmlns="http://www.w3.org/2000/svg">
        <style type="text/css">.st0{fill:#AFAFAF;} .st1{fill:#A3A3A3;} .st2{fill:#5B5B5B;}</style>
        {{string.Join("\n", parcalar)}}
        </svg>
        """;

    private static string Dolgu(string sinif, double x, double y, double en, double boy, double r) =>
        $"""<path class="{sinif}" tag="{sinif}0" d="{Dikdortgen(x, y, en, boy, r)}"/>""";

    /// <summary>Çizgi de dolgudur: dıştaki dikdörtgenden içteki çıkarılır.</summary>
    private static string Cizgi(string sinif, double x, double y, double en, double boy, double r, double k) =>
        $"""<path class="{sinif}" tag="{sinif}0" fill-rule="evenodd" d="{Dikdortgen(x, y, en, boy, r)} {Dikdortgen(x + k, y + k, en - 2 * k, boy - 2 * k, r - k)}"/>""";

    private static string Dikdortgen(double x, double y, double en, double boy, double r)
    {
        double sag = x + en, alt = y + boy, k = r * 0.4477; // çeyrek daireyi veren eğri noktası
        return string.Create(CultureInfo.InvariantCulture,
            $"M{x + r},{y}L{sag - r},{y}C{sag - k},{y} {sag},{y + k} {sag},{y + r}L{sag},{alt - r}C{sag},{alt - k} {sag - k},{alt} {sag - r},{alt}L{x + r},{alt}C{x + k},{alt} {x},{alt - k} {x},{alt - r}L{x},{y + r}C{x},{y + k} {x + k},{y} {x + r},{y}z");
    }
}
