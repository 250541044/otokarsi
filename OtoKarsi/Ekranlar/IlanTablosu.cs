using DevExpress.XtraEditors;
using OtoKarsi.Pencereler;

namespace OtoKarsi.Ekranlar;

/// <summary>İlan tablosunun bir satırı.</summary>
public record IlanSatiri(Ilan Ilan, int Favori, int Talep)
{
    public string Arac => Uygulama.Araclar.Bul(Ilan.AracId)?.TamAd ?? "";
    public int Yil => Ilan.Yil;
    public string Tur => Ilan.TurAdi;
    public string Fiyat => Ilan.FiyatMetni;
    public string Durum => Ilan.DurumAdi;
    public int Goruntulenme => Ilan.Goruntulenme ?? 0;
}

/// <summary>Kurumun kendi ilanları: hangisi ne kadar ilgi görüyor, düzenleme ve yayından kaldırma.</summary>
public class IlanTablosu : KayitListesi<IlanSatiri>
{
    private readonly SimpleButton _yayin, _duzenle, _sil;

    public event Action? Degisti;

    public IlanTablosu() : base("Henüz ilanın yok. \"Yeni ilan\" düğmesiyle ilk ilanını ver.")
    {
        Sutun(nameof(IlanSatiri.Arac), "Araç", 240);
        Sutun(nameof(IlanSatiri.Yil), "Yıl", 60);
        Sutun(nameof(IlanSatiri.Tur), "Tür", 80);
        Sutun(nameof(IlanSatiri.Fiyat), "Fiyat", 130);
        Sutun(nameof(IlanSatiri.Durum), "Durum", 110);
        Sutun(nameof(IlanSatiri.Goruntulenme), "Görüntülenme", 100);
        Sutun(nameof(IlanSatiri.Favori), "Favori", 70);
        Sutun(nameof(IlanSatiri.Talep), "Talep", 70);
        Tema.AnaDugme(Dugme("Yeni ilan", 130, () => Duzenle(new Ilan())), "Yeni ilan");
        _duzenle = Dugme("Düzenle", 110, () => { if (Secili is { } s) Duzenle(s.Ilan); });
        _yayin = Dugme("Yayından kaldır", 150, YayiniDegistir);
        _sil = Dugme("Sil", 80, Sil);
    }

    protected override int Kimlik(IlanSatiri satir) => satir.Ilan.Id;

    protected override List<IlanSatiri> Oku()
    {
        if (Uygulama.Hesap is not KurumHesabi kurum) return [];
        var favoriler = Uygulama.Db.Favoriler.Sayilar(kurum.Id);
        var talepler = Uygulama.Db.Talepler.KurumunTalepleri(kurum.Id).Where(t => t.IlanId is not null).CountBy(t => t.IlanId!.Value).ToDictionary();
        return Uygulama.Db.Ilanlar.KurumIlanlari(kurum.Id).OrderByDescending(i => i.Tarih)
            .Select(i => new IlanSatiri(i, favoriler.GetValueOrDefault(i.Id), talepler.GetValueOrDefault(i.Id))).ToList();
    }

    protected override void DugmeleriYenile()
    {
        _duzenle.Enabled = _yayin.Enabled = _sil.Enabled = Secili is not null;
        _yayin.Text = Secili?.Ilan.Yayinda == false ? "Yayınla" : "Yayından kaldır";
    }

    protected override void CiftTiklandi(IlanSatiri satir) => Duzenle(satir.Ilan);

    private void Duzenle(Ilan ilan)
    {
        Uygulama.HesabiTazele();
        if (Uygulama.Hesap is not KurumHesabi kurum) return;
        if (!kurum.IlanVerebilir) throw new KayitHatasi("Kurum hesabın henüz onaylanmadı. Yönetici onaylayınca ilan verebilirsin.");
        using var form = new IlanForm(ilan, kurum);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) Yenilendi();
    }

    private void YayiniDegistir()
    {
        if (Secili is not { Ilan: var ilan }) return;
        ilan.Yayinda = !ilan.Yayinda;
        try { Uygulama.Db.Ilanlar.Kaydet(ilan, Uygulama.Hesap!); }
        finally { Yenilendi(); }
    }

    private void Sil()
    {
        if (Secili is not { } satir || !Sor("Bu ilan silinsin mi? Bu işlem geri alınamaz.", "İlanı sil")) return;
        Uygulama.Db.Ilanlar.Sil(satir.Ilan.Id, Uygulama.Hesap!);
        Yenilendi();
    }

    private void Yenilendi()
    {
        Listele();
        Degisti?.Invoke();
    }
}

/// <summary>Müşterilerin kuruma verdiği puanlar.</summary>
public class YorumListesi : KayitListesi<Degerlendirme>
{
    public YorumListesi() : base("Henüz yorum yok. Müşteriler işleri tamamlanınca puan verebilir.")
    {
        Sutun(nameof(Degerlendirme.Yildizlar), "Puan", 100);
        Sutun(nameof(Degerlendirme.Yorum), "Yorum", 560);
        Sutun(nameof(Degerlendirme.Yazan), "Yazan", 140);
        Sutun(nameof(Degerlendirme.Tarih), "Tarih", 140);
    }

    private int _kurumId;

    public void Goster(int kurumId)
    {
        _kurumId = kurumId;
        Listele();
    }

    protected override int Kimlik(Degerlendirme d) => d.TalepId;
    protected override List<Degerlendirme> Oku() => Uygulama.Db.Talepler.Yorumlar(_kurumId);
    protected override void DugmeleriYenile() { }
}
