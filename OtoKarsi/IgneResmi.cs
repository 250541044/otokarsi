using System.Drawing.Drawing2D;

namespace OtoKarsi;

/// <summary>Haritada seçili yeri gösteren altın iğne. Ekran ölçeğine göre bir kez çizilir.</summary>
public sealed class IgneResmi : IDisposable
{
    private Bitmap? _resim;
    private int _dpi;

    public Image Ver(int dpi)
    {
        if (_resim is not null && _dpi == dpi) return _resim;
        _resim?.Dispose();
        _dpi = dpi;
        var o = dpi / 96f;
        _resim = new Bitmap((int)(36 * o), (int)(46 * o));
        using var g = Graphics.FromImage(_resim);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(o, o);
        using var damla = new GraphicsPath();
        damla.AddArc(3, 2, 30, 30, 150, 240);
        damla.AddLine(31, 24.5f, 18, 45);
        damla.CloseFigure();
        using var altin = new SolidBrush(Tema.Altin);
        using var siyah = new SolidBrush(Tema.AltinUstu);
        using var cizgi = new Pen(Tema.AltinUstu, 2) { LineJoin = LineJoin.Round };
        g.FillPath(altin, damla);
        g.DrawPath(cizgi, damla);
        g.FillEllipse(siyah, 12, 11, 12, 12);
        return _resim;
    }

    public void Dispose() => _resim?.Dispose();
}
