using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Veri;

public interface IIlanKayitlari
{
    /// <summary>Onaylı kurumların yayındaki ilanları.</summary>
    List<Ilan> Yayindakiler();
    /// <summary>Kurumun yayından kaldırdıkları da dahil bütün ilanları.</summary>
    List<Ilan> KurumIlanlari(int kurumId);
    /// <summary>Yeni ilan ekler ya da var olanı günceller. Fotoğraf null ise eskisi kalır.</summary>
    void Kaydet(Ilan ilan, Hesap yapan, byte[]? yeniFotograf = null);
    /// <summary>Her model için yayındaki ilan sayısı. İlanı olmayan model sözlükte yoktur.</summary>
    Dictionary<int, int> ModelSayilari();
    void Sil(int ilanId, Hesap yapan);
    byte[]? Fotograf(int ilanId);
    /// <summary>İlan son hâliyle. Silinmişse null.</summary>
    Ilan? Getir(int ilanId);
    /// <summary>İlan bir kez daha açıldı.</summary>
    void GoruntulendiSay(int ilanId);
    /// <summary>Bu model için daha önce yazılmış donanım paketleri.</summary>
    List<string> Donanimlar(int aracId);
}

public class IlanKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IIlanKayitlari
{
    public List<Ilan> Yayindakiler() => Oku(db =>
        db.Ilanlar.AsNoTracking().Include(i => i.Kurum).Where(i => i.Yayinda && i.Kurum!.Onayli).ToList());

    public List<Ilan> KurumIlanlari(int kurumId) => Oku(db =>
        db.Ilanlar.AsNoTracking().Include(i => i.Kurum).Where(i => i.KurumId == kurumId).ToList());

    public void Kaydet(Ilan ilan, Hesap yapan, byte[]? yeniFotograf = null)
    {
        if (ilan.Hatalar().FirstOrDefault() is { Mesaj: not null } hata) throw new KayitHatasi(hata.Mesaj);
        Ilan kayit = null!;
        Yaz(db =>
        {
            // Onay bu sırada kaldırılmış olabilir, bu yüzden veritabanındaki son duruma bakılır
            var kurum = db.Hesaplar.OfType<KurumHesabi>().SingleOrDefault(k => k.Id == yapan.Id && k.Onayli)
                ?? throw new KayitHatasi("İlan vermek için kurum hesabının onaylı olması gerekir.");
            if (!kurum.IlanTurleri.Contains(ilan.Tur)) throw new KayitHatasi("Rent a car araç satamaz, yalnızca kiralık ilan verebilir.");
            if (ilan.Id == 0) kayit = db.Ilanlar.Add(new Ilan { KurumId = yapan.Id }).Entity;
            else
            {
                kayit = db.Ilanlar.SingleOrDefault(i => i.Id == ilan.Id) ?? throw new KayitHatasi("Bu ilan silinmiş.");
                if (kayit.KurumId != yapan.Id) throw new KayitHatasi("Yalnızca kendi ilanını değiştirebilirsin.");
            }
            kayit.AracId = ilan.AracId;
            kayit.Tur = ilan.Tur;
            kayit.Yil = ilan.Yil;
            kayit.Kilometre = ilan.Kilometre;
            kayit.Fiyat = ilan.Fiyat;
            kayit.Yakit = ilan.Yakit;
            kayit.Vites = ilan.Vites;
            kayit.Renk = ilan.Renk;
            kayit.Donanim = ilan.Donanim;
            kayit.Sehir = ilan.Sehir;
            kayit.Aciklama = ilan.Aciklama;
            kayit.Yayinda = ilan.Yayinda;
            if (ilan.Yayinda) kayit.Satildi = null; // yeniden yayına alınan araç satılmamıştır
            kayit.Koltuk = ilan.Koltuk;
            kayit.Bagaj = ilan.Bagaj;
            kayit.Tuketim = ilan.Tuketim;
            kayit.Beygir = ilan.Beygir;
            kayit.Cekis = ilan.Cekis;
            kayit.Hasar = ilan.Hasar;
            kayit.DonanimListesi = ilan.DonanimListesi;
            var kiralik = ilan.Tur == IlanTuru.Kiralik;
            kayit.GunlukKm = kiralik ? ilan.GunlukKm : null;
            kayit.Depozito = kiralik ? ilan.Depozito : null;
            kayit.EnAzYas = kiralik ? ilan.EnAzYas : null;
            kayit.EnAzEhliyetYili = kiralik ? ilan.EnAzEhliyetYili : null;
            if (yeniFotograf is null) return;
            kayit.FotografNo++;
            kayit.Fotograf = db.IlanFotograflari.Find(kayit.Id) ?? new IlanFotografi();
            kayit.Fotograf.Veri = yeniFotograf;
        });
        ilan.Id = kayit.Id;
        ilan.KurumId = kayit.KurumId;
        ilan.FotografNo = kayit.FotografNo;
    }

    public Dictionary<int, int> ModelSayilari() => Oku(db =>
        db.Ilanlar.Where(i => i.Yayinda && i.Kurum!.Onayli).GroupBy(i => i.AracId)
            .Select(g => new { g.Key, Sayi = g.Count() }).ToDictionary(g => g.Key, g => g.Sayi));

    public void Sil(int ilanId, Hesap yapan) => Yaz(db =>
    {
        if (db.Ilanlar.SingleOrDefault(i => i.Id == ilanId) is not { } ilan) return;
        if (ilan.KurumId != yapan.Id && !yapan.AraclariYonetebilir) throw new KayitHatasi("Yalnızca kendi ilanını silebilirsin.");
        db.Ilanlar.Remove(ilan);
    });

    public byte[]? Fotograf(int ilanId) => Oku(db => db.IlanFotograflari.AsNoTracking().FirstOrDefault(f => f.IlanId == ilanId)?.Veri);

    public Ilan? Getir(int ilanId) => Oku(db => db.Ilanlar.AsNoTracking().Include(i => i.Kurum).SingleOrDefault(i => i.Id == ilanId));

    public void GoruntulendiSay(int ilanId) =>
        Yaz(db => db.Ilanlar.Where(i => i.Id == ilanId).ExecuteUpdate(s => s.SetProperty(i => i.Goruntulenme, i => (i.Goruntulenme ?? 0) + 1)));

    public List<string> Donanimlar(int aracId) => Oku(db =>
        db.Ilanlar.Where(i => i.AracId == aracId && i.Donanim != "").Select(i => i.Donanim).Distinct().OrderBy(d => d).ToList());
}
