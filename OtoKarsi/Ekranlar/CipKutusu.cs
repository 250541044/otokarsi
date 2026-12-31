using System.Net;
using System.Text;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Birden çok seçilebilen yuvarlak etiketler (bayraklı ülke, kasa ve yakıt düğmeleri).</summary>
public class CipKutusu : HtmlContentControl
{
    /// <summary>Bayrak, varsa ImageCollection'daki adıdır.</summary>
    public record Cip(string Deger, string Yazi, int Sayi, string Bayrak = "");

    private readonly HashSet<string> _secili = [];
    private List<Cip> _cipler = [];

    public event Action? SecimDegisti;

    public IReadOnlySet<string> Secili => _secili;

    public CipKutusu()
    {
        AutoScroll = false;
        AllowContentSelection = DefaultBoolean.False;
        ElementMouseClick += (_, e) =>
        {
            if (!int.TryParse(e.ElementId?.TrimStart('c'), out var sira) || sira >= _cipler.Count) return;
            Degistir(_cipler[sira].Deger);
        };
        UserLookAndFeel.Default.StyleChanged += TemaDegisti;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
        base.Dispose(disposing);
    }

    public void Doldur(IEnumerable<Cip> cipler)
    {
        _cipler = cipler.ToList();
        _secili.IntersectWith(_cipler.Select(c => c.Deger));
        Ciz();
    }

    public void Degistir(string deger)
    {
        if (!_secili.Remove(deger)) _secili.Add(deger);
        Ciz();
        SecimDegisti?.Invoke();
    }

    public void Temizle()
    {
        _secili.Clear();
        Ciz();
    }

    private void TemaDegisti(object? gonderen, EventArgs e) => Ciz();

    private void Ciz()
    {
        var html = new StringBuilder("<div class='kutu'>");
        for (var i = 0; i < _cipler.Count; i++)
        {
            var c = _cipler[i];
            var bayrak = c.Bayrak == "" ? "" : $"<img class='bayrak' src='{c.Bayrak}'/>";
            html.Append($"<div id='c{i}' class='cip{(_secili.Contains(c.Deger) ? " secili" : "")}'>{bayrak}<div>{WebUtility.HtmlEncode(Dil.Cevir(c.Yazi))}</div><div class='sayi'>{c.Sayi}</div></div>");
        }
        html.Append("</div>");
        HtmlTemplate.Set(html.ToString(), $$"""
            .kutu { display: flex; flex-direction: row; flex-wrap: wrap; font-family: 'Segoe UI'; }
            .cip { display: flex; flex-direction: row; align-items: center; margin: 0px 6px 6px 0px; padding: 6px 11px; border-radius: 16px; border: 1px solid {{Renkler.Kod("Cizgi4")}}; color: {{Renkler.Kod("Metin2")}}; font-size: 13px; cursor: pointer; }
            .cip:hover { border: 1px solid {{Renkler.Kod("VurguYazi")}}; }
            .secili { background-color: {{Renkler.Kod("Vurgu")}}; border: 1px solid {{Renkler.Kod("Vurgu")}}; color: #0A0A0A; }
            .sayi { margin-left: 5px; font-size: 12px; opacity: 0.7; }
            .bayrak { width: 18px; height: 12px; margin-right: 7px; }
            """);
    }
}
