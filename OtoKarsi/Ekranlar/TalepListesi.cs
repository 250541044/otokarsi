using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtoKarsi.Pencereler;

namespace OtoKarsi.Ekranlar;

/// <summary>Kiralama ve satın alma talepleri. Seçili talebin notu, telefonu ve cevabı tablonun altında yazar.</summary>
public abstract class TalepListesi : KayitListesi<Talep>
{
    private readonly LabelControl _ayrinti = new() { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 92, Padding = new Padding(4, 8, 4, 0) };

    protected TalepListesi(string bosYazisi, string karsiAlan, string karsiBaslik) : base(bosYazisi)
    {
        Sutun(nameof(Talep.Baslik), "Araç", 260);
        Sutun(karsiAlan, karsiBaslik, 170);
        Sutun(nameof(Talep.TurAdi), "Talep", 100);
        Sutun(nameof(Talep.TarihAraligi), "Tarihler", 190);
        Sutun(nameof(Talep.TutarMetni), "Tutar", 110);
        Sutun(nameof(Talep.DurumAdi), "Durum", 130);
        Sutun(nameof(Talep.Tarih), "Gönderildi", 140);
        Gorunum.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(Talep.DurumAdi) && Gorunum.GetRow(e.RowHandle) is Talep { Durum: TalepDurumu.Bekliyor or TalepDurumu.Kabul })
                e.Appearance.ForeColor = Tema.AltinYazi;
        };
        _ayrinti.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _ayrinti.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        Controls.Add(_ayrinti);
    }

    protected override int Kimlik(Talep talep) => talep.Id;

    protected abstract string Ayrinti(Talep talep);

    protected override void DugmeleriYenile() => _ayrinti.Text = Secili is { } talep ? Ayrinti(talep) : "";

    protected static string Satir(string ad, string deger) => deger == "" ? "" : $"{ad}: {deger}\n";
}

/// <summary>Müşterinin gönderdiği talepler: iptal eder, bitince kurumu puanlar.</summary>
public class MusteriTalepleri : TalepListesi
{
    private readonly SimpleButton _iptal, _puanla, _yaz;

    public event Action<int>? MesajIstendi;

    public MusteriTalepleri() : base("Henüz talebin yok. İlanlar sayfasından bir aracı kiralayabilir ya da satın almak isteyebilirsin.", nameof(Talep.KurumAdi), "Kurum")
    {
        _puanla = Dugme("Puan ver", 130, Puanla);
        Tema.AnaDugme(_puanla, "Puan ver");
        _yaz = Dugme("Kuruma yaz", 130, () => { if (Secili is { } t) MesajIstendi?.Invoke(t.KurumId); });
        _iptal = Dugme("Talebi iptal et", 150, IptalEt);
    }

    protected override List<Talep> Oku() => Uygulama.Hesap is KullaniciHesabi hesap ? Uygulama.Db.Talepler.KullanicininTalepleri(hesap.Id) : [];

    protected override string Ayrinti(Talep t) =>
        Satir("Kurumun telefonu", t.Kurum?.Telefon ?? "") + Satir("Notun", t.Not) + Satir("Kurumun cevabı", t.Cevap)
        + (t.Durum == TalepDurumu.Kabul ? "Ödemeyi kurumda yaparsın, programdan para alınmaz." : t.Degerlendirme is { } d ? $"Verdiğin puan: {d.Yildizlar} {d.Yorum}" : "");

    protected override void DugmeleriYenile()
    {
        base.DugmeleriYenile();
        _iptal.Enabled = Secili?.IptalEdilebilir == true;
        _puanla.Enabled = Secili?.Puanlanabilir == true;
        _yaz.Enabled = Secili is not null;
    }

    private void IptalEt()
    {
        if (Secili is not { } talep || !Sor("Bu talep iptal edilsin mi?", "Talebi iptal et")) return;
        Uygulama.Db.Talepler.IptalEt(talep.Id, Uygulama.Hesap!);
        Listele();
    }

    private void Puanla()
    {
        if (Secili is not { } talep) return;
        using var form = new PuanForm(talep);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) Listele();
    }
}

/// <summary>Kuruma gelen talepler: kabul eder, reddeder, iş bitince tamamlar. Liste Excel'e aktarılabilir.</summary>
public class KurumTalepleri : TalepListesi
{
    private readonly SimpleButton _kabul, _red, _tamamla, _iptal, _yaz;

    public event Action<int>? MesajIstendi;
    public event Action? Degisti;

    public KurumTalepleri() : base("Henüz talep gelmedi. Müşteriler ilanlarından kiralama ya da satın alma isteyince burada görünür.", nameof(Talep.MusteriAdi), "Müşteri")
    {
        _kabul = Dugme("Kabul et", 120, () => Cevapla(true));
        Tema.AnaDugme(_kabul, "Kabul et");
        _red = Dugme("Reddet", 100, () => Cevapla(false));
        _tamamla = Dugme("Tamamlandı", 120, Tamamla);
        _iptal = Dugme("İptal et", 100, IptalEt);
        _yaz = Dugme("Müşteriye yaz", 140, () => { if (Secili is { } t) MesajIstendi?.Invoke(t.KullaniciId); });
        Dugme("Excel'e aktar", 130, Aktar);
    }

    protected override List<Talep> Oku() => Uygulama.Hesap is KurumHesabi kurum ? Uygulama.Db.Talepler.KurumunTalepleri(kurum.Id) : [];

    protected override string Ayrinti(Talep t) => Satir("Müşterinin telefonu", t.Telefon) + Satir("Müşterinin notu", t.Not) + Satir("Cevabın", t.Cevap)
        + (t.Degerlendirme is { } d ? $"Müşterinin puanı: {d.Yildizlar} {d.Yorum}" : "");

    protected override void DugmeleriYenile()
    {
        base.DugmeleriYenile();
        _kabul.Enabled = _red.Enabled = Secili?.Durum == TalepDurumu.Bekliyor;
        _tamamla.Enabled = _iptal.Enabled = Secili?.Durum == TalepDurumu.Kabul;
        _yaz.Enabled = Secili is not null;
    }

    private void Cevapla(bool kabul)
    {
        if (Secili is not { } talep) return;
        using var form = new MetinForm(kabul ? "Talebi kabul et" : "Talebi reddet", kabul
                ? talep.Tur == IlanTuru.Satilik ? "Kabul edince ilan yayından kalkar ve araç bu müşteriye ayrılır. İstersen not yaz." : "Araç bu tarihlerde müşteriye ayrılır. İstersen teslim yeri ve saatini yaz."
                : "Müşteriye nedenini yazabilirsin.",
            kabul ? "Kabul et" : "Reddet", false, cevap => Uygulama.Db.Talepler.Cevapla(talep.Id, kabul, cevap, Uygulama.Hesap!));
        if (form.ShowDialog(FindForm()) == DialogResult.OK) Yenilendi();
    }

    private void Tamamla()
    {
        if (Secili is not { } talep || !Sor(talep.Tur == IlanTuru.Kiralik ? "Araç geri geldi mi? Kiralama tamamlandı olarak kaydedilir." : "Araç teslim edildi mi? Satış tamamlandı olarak kaydedilir.", "Talebi tamamla")) return;
        Uygulama.Db.Talepler.Tamamla(talep.Id, Uygulama.Hesap!);
        Yenilendi();
    }

    private void IptalEt()
    {
        if (Secili is not { } talep || !Sor("Kabul ettiğin bu talep iptal edilsin mi?", "Talebi iptal et")) return;
        Uygulama.Db.Talepler.IptalEt(talep.Id, Uygulama.Hesap!);
        Yenilendi();
    }

    private void Yenilendi()
    {
        Listele();
        Degisti?.Invoke();
    }

    private void Aktar()
    {
        using var kaydet = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = $"{Dil.Cevir("talepler")}-{DateTime.Today:yyyy-MM-dd}.xlsx" };
        if (kaydet.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            Gorunum.ExportToXlsx(kaydet.FileName);
            Kutucuk.Goster(FindForm(), "Liste kaydedildi.", "Excel'e aktar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (IOException) { Kutucuk.Goster(FindForm(), "Dosya yazılamadı. Excel'de açıksa kapatıp yeniden dene.", "Excel'e aktar", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
