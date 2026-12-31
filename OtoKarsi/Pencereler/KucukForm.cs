using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace OtoKarsi.Pencereler;

/// <summary>Tek iş yapan küçük pencerelerin ortak yanı: üstte açıklama, ortada alanlar, altta hata yazısı ve iki düğme.</summary>
public abstract class KucukForm : XtraForm
{
    private readonly LayoutControl _duzen = new() { Dock = DockStyle.Fill, AllowCustomization = false };
    private readonly LabelControl _hata = new() { AutoSizeMode = LabelAutoSizeMode.None, Text = " " };

    protected KucukForm(string baslik, string aciklama)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = baslik;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        _duzen.Root.GroupBordersVisible = false;
        _duzen.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(22, 22, 14, 16);
        _hata.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        if (aciklama != "") Yazi(aciklama, 48);
    }

    /// <summary>İşi yapar. Kurala uymuyorsa KayitHatasi verir, pencere açık kalır.</summary>
    protected abstract void Kaydet();

    protected LayoutControlItem Alan(string etiket, Control kutu, int yukseklik = 0)
    {
        var alan = _duzen.Root.AddItem(etiket, kutu);
        alan.TextLocation = Locations.Top;
        alan.TextVisible = etiket != "";
        if (yukseklik > 0) Yukseklik(alan, yukseklik);
        if (kutu is MemoEdit memo) memo.Properties.ScrollBars = ScrollBars.None;
        return alan;
    }

    protected LabelControl Yazi(string metin, int yukseklik)
    {
        var yazi = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.None };
        yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        Alan("", yazi, yukseklik);
        return yazi;
    }

    /// <summary>Kurucunun sonunda çağrılır.</summary>
    protected void Bitir(string dugme, Size boyut)
    {
        Alan("", _hata, 40);
        _hata.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _duzen.Root.AddItem(new EmptySpaceItem());
        var vazgec = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel };
        var tamam = new SimpleButton();
        Tema.AnaDugme(tamam, dugme);
        tamam.Click += (_, _) => Dene();
        var sol = Alan("", vazgec, 46);
        var sag = _duzen.Root.AddItem("", tamam, sol, DevExpress.XtraLayout.Utils.InsertType.Right);
        sag.TextVisible = false;
        Yukseklik(sag, 46);
        CancelButton = vazgec;
        Controls.Add(_duzen);
        ClientSize = boyut;
        ResumeLayout(false);
    }

    private static void Yukseklik(LayoutControlItem alan, int yukseklik)
    {
        alan.SizeConstraintsType = SizeConstraintsType.Custom;
        alan.MinSize = new Size(40, yukseklik);
        alan.MaxSize = new Size(0, yukseklik);
    }

    private void Dene()
    {
        _hata.Text = " ";
        try
        {
            Kaydet();
            DialogResult = DialogResult.OK;
        }
        catch (KayitHatasi hata) { _hata.Text = hata.Message; }
    }
}

/// <summary>Kısa bir metin yazdırır: talebe cevap ya da mesaj.</summary>
public class MetinForm : KucukForm
{
    private readonly MemoEdit _metin = new();
    private readonly bool _zorunlu;
    private readonly Action<string> _kaydet;

    public MetinForm(string baslik, string aciklama, string dugme, bool zorunlu, Action<string> kaydet) : base(baslik, aciklama)
    {
        (_zorunlu, _kaydet) = (zorunlu, kaydet);
        _metin.Properties.MaxLength = Mesaj.EnUzun;
        Alan("", _metin, 140);
        Bitir(dugme, new Size(500, 340));
    }

    protected override void Kaydet()
    {
        if (_zorunlu && _metin.Text.Trim() == "") throw new KayitHatasi("Bir şey yaz.");
        _kaydet(_metin.Text);
    }
}

/// <summary>Tamamlanan işten sonra kuruma puan ve yorum.</summary>
public class PuanForm : KucukForm
{
    private readonly RatingControl _puan = new();
    private readonly MemoEdit _yorum = new();
    private readonly Talep _talep;

    public PuanForm(Talep talep) : base("Puan ver", $"{talep.KurumAdi} · {talep.Baslik}")
    {
        _talep = talep;
        _puan.Properties.ItemCount = 5;
        _puan.Properties.FillPrecision = RatingItemFillPrecision.Full;
        _yorum.Properties.MaxLength = 500;
        Alan("Puanın", _puan, 60);
        Alan("Yorumun (isteğe bağlı, herkes görür)", _yorum, 130);
        Bitir("Gönder", new Size(500, 400));
    }

    protected override void Kaydet() => Uygulama.Db.Talepler.Puanla(_talep.Id, (int)_puan.Rating, _yorum.Text, Uygulama.Hesap!);
}
