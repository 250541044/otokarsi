using System.Windows.Forms.Integration;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraTab;
using OtoKarsi.Pencereler;
using OtoKarsi.Vitrin;

namespace OtoKarsi.Ekranlar;

/// <summary>Giriş yapan kişinin kendi sayfası. Müşteri ve kurum sayfaları bundan türer: başlık, sekmeler ve mesajlar ortaktır.</summary>
public abstract class PanelEkrani : XtraUserControl
{
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
    private readonly LabelControl _baslik = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 66 };
    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };
    private readonly MesajSayfasi _mesajlar = new();
    private XtraTabPage _mesajSekmesi = null!;

    /// <summary>Bekleyen iş sayısı değişmiş olabilir, menü yenilensin.</summary>
    public event Action? BildirimDegisti;

    protected PanelEkrani()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(1130, 800);
        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 25F);
        _icerik.Controls.AddRange([_sekmeler, _baslik]);
        Controls.Add(_icerik);
        _mesajlar.Degisti += BildirimYenile;
        _mesajlar.IlanIstendi += IlaniAc;
        _mesajlar.TalepIstendi += TalepleriAc;
        _mesajlar.Bakiliyor = () => FindForm() is { WindowState: not FormWindowState.Minimized };
    }

    protected abstract string Baslik { get; }

    /// <summary>Türeyen sınıfın sekmelerini yeniden okur.</summary>
    protected abstract void SekmeleriYenile();

    /// <summary>Sohbetteki "Talebi aç" düğmesi.</summary>
    protected abstract void TalepleriAc();

    /// <summary>Türeyen sınıf sekmelerini ekledikten sonra çağırır.</summary>
    protected void Bitir()
    {
        ResumeLayout(false);
        _sekmeler.SelectedPageChanged += (_, _) => Yenile();
    }

    protected XtraTabPage Sekme(string ad, Control icerik)
    {
        var sekme = new XtraTabPage { Text = ad, Padding = new Padding(0, 10, 0, 0) };
        icerik.Dock = DockStyle.Fill;
        sekme.Controls.Add(icerik);
        _sekmeler.TabPages.Add(sekme);
        return sekme;
    }

    protected void MesajSekmesiEkle() => _mesajSekmesi = Sekme("Mesajlar", new ElementHost { Child = _mesajlar });

    protected bool AcikMi(XtraTabPage sekme) => _sekmeler.SelectedTabPage == sekme;

    protected void SekmeyeGec(XtraTabPage sekme) => _sekmeler.SelectedTabPage = sekme;

    /// <summary>Sayfa her açıldığında ve sekme değişince çağrılır.</summary>
    public void Yenile()
    {
        if (Uygulama.Hesap is null) return;
        _baslik.Text = Baslik;
        SekmeleriYenile();
        if (AcikMi(_mesajSekmesi)) _mesajlar.Yenile();
        BildirimYenile();
    }

    /// <param name="karsiId">Verilmezse son konuşma açılır.</param>
    public void MesajlariAc(int? karsiId = null)
    {
        _sekmeler.SelectedTabPage = _mesajSekmesi;
        _mesajlar.Yenile(karsiId);
    }

    protected void BildirimYenile() => BildirimDegisti?.Invoke();

    protected void IlaniAc(Ilan ilan)
    {
        if (Uygulama.Araclar.Bul(ilan.AracId) is not { } arac) return;
        using var form = new IlanDetayForm(ilan, arac);
        form.ShowDialog(FindForm());
        Yenile();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (_icerik is null) return;
        var kenar = Tema.KenarBoslugu(this);
        _icerik.Padding = new Padding(kenar, LogicalToDeviceUnits(10), kenar, LogicalToDeviceUnits(16));
    }
}

/// <summary>Müşterinin sayfası: talepleri, favorileri ve mesajları.</summary>
public class HesabimEkrani : PanelEkrani
{
    private readonly MusteriTalepleri _talepler = new();
    private readonly IlanKartlari _favoriler = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _favoriYok = new() { Text = "Henüz favorin yok. Bir ilanı açıp \"Favorilere ekle\" düğmesine bas.", Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly XtraTabPage _talepSekmesi, _favoriSekmesi;

    public HesabimEkrani()
    {
        _favoriYok.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        var favoriler = new PanelControl { BorderStyle = BorderStyles.NoBorder };
        favoriler.Controls.AddRange([_favoriler, _favoriYok]);
        _talepSekmesi = Sekme("Taleplerim", _talepler);
        _favoriSekmesi = Sekme("Favorilerim", favoriler);
        MesajSekmesiEkle();
        _talepler.MesajIstendi += id => MesajlariAc(id);
        _favoriler.IlanIstendi += IlaniAc;
        Bitir();
    }

    protected override void TalepleriAc() => SekmeyeGec(_talepSekmesi);

    protected override string Baslik => $"Merhaba, {Uygulama.Hesap!.GorunenAd}";

    protected override void SekmeleriYenile()
    {
        if (Uygulama.Hesap is not KullaniciHesabi hesap) return;
        if (AcikMi(_talepSekmesi))
        {
            _talepler.Listele();
            Uygulama.Db.Talepler.CevaplariGorulduYap(hesap.Id);
        }
        if (!AcikMi(_favoriSekmesi)) return;
        var ilanlar = Uygulama.Db.Favoriler.Ilanlar(hesap.Id).Where(i => Uygulama.Araclar.Bul(i.AracId) is not null).ToList();
        _favoriler.Goster(ilanlar);
        _favoriler.Visible = ilanlar.Count > 0;
        _favoriYok.Visible = ilanlar.Count == 0;
    }
}
