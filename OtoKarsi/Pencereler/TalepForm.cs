using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Mask;

namespace OtoKarsi.Pencereler;

/// <summary>Kiralama ve satın alma penceresinin ortak alanları: telefon ve not. Ödeme alınmaz, talep kuruma gider.</summary>
public abstract class TalepForm : KucukForm
{
    protected const string OdemeYazisi = "Talep kuruma gider, kurum kabul edince haber gelir. Ödeme programdan alınmaz, kurumda yaparsın.";

    private readonly TextEdit _telefon = new();
    private readonly MemoEdit _not = new();

    protected TalepForm(Ilan ilan, Arac arac, string is_) : base($"{is_}: {arac.TamAd}", OdemeYazisi) => Ilan = ilan;

    protected Ilan Ilan { get; }
    protected string Telefon => _telefon.Text;
    protected string Not => _not.Text;

    public static TalepForm Olustur(Ilan ilan, Arac arac) => ilan.Tur == IlanTuru.Kiralik ? new KiralaForm(ilan, arac) : new SatinAlForm(ilan, arac);

    protected void IletisimAlanlari()
    {
        _telefon.Properties.MaskSettings.Configure<MaskSettings.Simple>(m => m.MaskExpression = "0000 000 00 00");
        _telefon.Text = (Uygulama.Hesap as KullaniciHesabi)?.CepTelefonu ?? "";
        _not.Properties.MaxLength = 500;
        Alan("Telefonun", _telefon);
        Alan("Kuruma notun (isteğe bağlı)", _not, 110);
    }
}

/// <summary>Alış ve geri verme günü seçilir, tutar hemen hesaplanır. Dolu günler takvimde kapalıdır.</summary>
public class KiralaForm : TalepForm
{
    private readonly DateEdit _baslangic = new(), _bitis = new();
    private readonly LabelControl _tutar;
    private readonly List<(DateOnly Baslangic, DateOnly Bitis)> _dolu;

    public KiralaForm(Ilan ilan, Arac arac) : base(ilan, arac, "Kirala")
    {
        _dolu = Uygulama.Db.Talepler.DoluTarihler(ilan.Id);
        var ilk = DateTime.Today.AddDays(1);
        while (_dolu.Any(d => DateOnly.FromDateTime(ilk) >= d.Baslangic && DateOnly.FromDateTime(ilk) < d.Bitis)) ilk = ilk.AddDays(1);
        _baslangic.DateTime = ilk;
        _bitis.DateTime = ilk.AddDays(1);
        _baslangic.Properties.MinValue = DateTime.Today;
        _bitis.Properties.MinValue = DateTime.Today.AddDays(1);
        _baslangic.Properties.DisableCalendarDate += (_, e) => e.IsDisabled = _dolu.Any(d => DateOnly.FromDateTime(e.Date) >= d.Baslangic && DateOnly.FromDateTime(e.Date) < d.Bitis);
        _bitis.Properties.DisableCalendarDate += (_, e) => e.IsDisabled = _dolu.Any(d => DateOnly.FromDateTime(e.Date) > d.Baslangic && DateOnly.FromDateTime(e.Date) <= d.Bitis);

        var alis = Alan("Alış günü", _baslangic);
        Alan("Geri verme günü", _bitis).Move(alis, DevExpress.XtraLayout.Utils.InsertType.Right);
        if (_dolu.Count > 0) Yazi("Dolu tarihler: " + string.Join(", ", _dolu.Select(d => $"{d.Baslangic:dd.MM} - {d.Bitis:dd.MM}")), 44);
        _tutar = Yazi("", 44);
        _tutar.Appearance.Font = new Font("Segoe UI Semibold", 13F);
        _tutar.Appearance.ForeColor = Tema.AltinYazi;
        IletisimAlanlari();
        _baslangic.EditValueChanged += (_, _) =>
        {
            if (_bitis.DateTime <= _baslangic.DateTime) _bitis.DateTime = _baslangic.DateTime.AddDays(1);
            TutariYaz();
        };
        _bitis.EditValueChanged += (_, _) => TutariYaz();
        TutariYaz();
        Bitir("Kiralama talebi gönder", new Size(560, _dolu.Count > 0 ? 590 : 540));
    }

    private int Gun => Talep.GunSayisi(DateOnly.FromDateTime(_baslangic.DateTime), DateOnly.FromDateTime(_bitis.DateTime));

    private void TutariYaz() => _tutar.Text = Gun < 1 ? "Geri verme günü alış gününden sonra olmalı."
        : $"{Gun} gün × ₺ {Ilan.Fiyat:N0} = ₺ {Gun * Ilan.Fiyat:N0}" + (Ilan.Depozito is > 0 and { } d ? $"  (depozito ₺ {d:N0})" : "");

    protected override void Kaydet() => Uygulama.Db.Talepler.Kirala(Ilan.Id, DateOnly.FromDateTime(_baslangic.DateTime), DateOnly.FromDateTime(_bitis.DateTime), Telefon, Not, Uygulama.Hesap!);
}

/// <summary>Aracı ilandaki fiyattan ya da teklif vererek satın alma isteği.</summary>
public class SatinAlForm : TalepForm
{
    private readonly SpinEdit _teklif = new();

    public SatinAlForm(Ilan ilan, Arac arac) : base(ilan, arac, "Satın al")
    {
        Kutular.Sayi(_teklif, 5_000, 1_000_000_000, "₺ {0:N0}");
        _teklif.Value = ilan.Fiyat;
        Alan($"Teklifin (ilandaki fiyat ₺ {ilan.Fiyat:N0})", _teklif);
        IletisimAlanlari();
        Bitir("Satın alma talebi gönder", new Size(560, 480));
    }

    protected override void Kaydet() => Uygulama.Db.Talepler.SatinAl(Ilan.Id, _teklif.Value, Telefon, Not, Uygulama.Hesap!);
}
