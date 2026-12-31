using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Mask;

namespace OtoKarsi.Pencereler;

/// <summary>Kiralama talebi: alış ve geri verme günü seçilir, tutar hemen hesaplanır. Dolu günler takvimde kapalıdır. Ödeme alınmaz, talep kuruma gider.</summary>
public class KiralaForm : KucukForm
{
    private const string OdemeYazisi = "Talep kuruma gider, kurum kabul edince haber gelir. Ödeme programdan alınmaz, kurumda yaparsın.";

    private readonly TextEdit _telefon = new();
    private readonly MemoEdit _not = new();
    private readonly DateEdit _baslangic = new(), _bitis = new();
    private readonly LabelControl _tutar;
    private readonly Ilan _ilan;
    private readonly List<(DateOnly Baslangic, DateOnly Bitis)> _dolu;

    public KiralaForm(Ilan ilan, Arac arac) : base($"Kirala: {arac.TamAd}", OdemeYazisi)
    {
        _ilan = ilan;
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

    private void IletisimAlanlari()
    {
        _telefon.Properties.MaskSettings.Configure<MaskSettings.Simple>(m => m.MaskExpression = "0000 000 00 00");
        _telefon.Text = (Uygulama.Hesap as KullaniciHesabi)?.CepTelefonu ?? "";
        _not.Properties.MaxLength = 500;
        Alan("Telefonun", _telefon);
        Alan("Kuruma notun (isteğe bağlı)", _not, 110);
    }

    private int Gun => Talep.GunSayisi(DateOnly.FromDateTime(_baslangic.DateTime), DateOnly.FromDateTime(_bitis.DateTime));

    private void TutariYaz() => _tutar.Text = Gun < 1 ? "Geri verme günü alış gününden sonra olmalı."
        : $"{Gun} gün × ₺ {_ilan.Fiyat:N0} = ₺ {Gun * _ilan.Fiyat:N0}" + (_ilan.Depozito is > 0 and { } d ? $"  (depozito ₺ {d:N0})" : "");

    protected override void Kaydet() => Uygulama.Db.Talepler.Kirala(_ilan.Id, DateOnly.FromDateTime(_baslangic.DateTime), DateOnly.FromDateTime(_bitis.DateTime), _telefon.Text, _not.Text, Uygulama.Hesap!);
}
