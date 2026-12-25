using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace OtoKarsi.Ekranlar;

/// <summary>Yönetim sayfasındaki ayar bölümlerinin ortak yapısı: durum yazısı, kutular, düğmeler ve sonuç mesajı alt alta durur.</summary>
public abstract class AyarBolumu : PanelControl
{
    private readonly LabelControl _mesaj = Yazi(48);
    protected LabelControl Durum { get; } = Yazi(58);

    protected AyarBolumu() => BorderStyle = BorderStyles.NoBorder;

    /// <summary>Kayıtlı ayara göre durum yazısını ve düğmeleri yeniler.</summary>
    public abstract void Yenile();

    /// <summary>Denetimler verilen sırayla yukarıdan aşağıya dizilir.</summary>
    protected void Diz(params Control[] denetimler)
    {
        var kutu = new PanelControl { Dock = DockStyle.Left, Width = 684, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(24, 14, 0, 0) };
        // Üste yaslanan denetimlerde son eklenen en üstte durur
        kutu.Controls.AddRange([_mesaj, .. denetimler.Reverse(), Durum]);
        Controls.Add(kutu);
        Yenile();
    }

    protected static PanelControl Dugmeler(SimpleButton ana, SimpleButton diger)
    {
        var serit = new PanelControl { Dock = DockStyle.Top, Height = 44, BorderStyle = BorderStyles.NoBorder };
        serit.Controls.AddRange([diger, new PanelControl { Dock = DockStyle.Left, Width = 10, BorderStyle = BorderStyles.NoBorder }, ana]);
        return serit;
    }

    protected void Bildir(string mesaj, bool hata)
    {
        _mesaj.Text = mesaj;
        _mesaj.Appearance.ForeColor = hata ? DXSkinColors.ForeColors.Critical : Color.Empty;
    }

    protected static LabelControl Etiket(string yazi)
    {
        var etiket = Yazi(32, yazi);
        etiket.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
        return etiket;
    }

    /// <summary>Yüksekliği metne göre büyüyen açıklama.</summary>
    protected static LabelControl Aciklama(string metin)
    {
        var aciklama = Yazi(0, metin);
        aciklama.AutoSizeMode = LabelAutoSizeMode.Vertical;
        aciklama.Padding = new Padding(0, 8, 0, 10);
        return aciklama;
    }

    private static LabelControl Yazi(int yukseklik, string metin = "")
    {
        var yazi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = yukseklik, Text = metin };
        yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        return yazi;
    }
}
