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
    /// <summary>Her model için yayındaki ilan sayısı ve en düşük günlük kira. İlanı olmayan model sözlükte yoktur.</summary>
    Dictionary<int, ModelIlanlari> ModelIlanlari();
    void Sil(int ilanId, Hesap yapan);
    byte[]? Fotograf(int ilanId);
    /// <summary>İlan son hâliyle. Silinmişse null.</summary>
    Ilan? Getir(int ilanId);
    /// <summary>İlan bir kez daha açıldı.</summary>
    void GoruntulendiSay(int ilanId);
    /// <summary>Bu model için daha önce yazılmış donanım paketleri.</summary>
    List<string> Donanimlar(int aracId);
}

/// <summary>Bir modelin yayındaki ilanları: kaç tane ve en ucuzunun günlük kirası.</summary>
public record ModelIlanlari(int Sayi, decimal EnDusuk);

public class IlanKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IIlanKayitlari
{
    public List<Ilan> Yayindakiler() => Oku(db =>
        KiradaOlanlar(db, db.Ilanlar.AsNoTracking().Include(i => i.Kurum).Where(i => i.Yayinda && i.Kurum!.Onayli).ToList()));

    public List<Ilan> KurumIlanlari(int kurumId) => Oku(db =>
        KiradaOlanlar(db, db.Ilanlar.AsNoTracking().Include(i => i.Kurum).Where(i => i.KurumId == kurumId).ToList()));

    /// <summary>İlanlara aracın şu an kirada olup olmadığını ve ne zaman boşalacağını yazar.</summary>
    internal static List<Ilan> KiradaOlanlar(OtoKarsiBaglami db, List<Ilan> ilanlar)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        // Çok ilan varken hepsinin numarası sorguya yazılmaz, kabul edilmiş kiralamalar zaten azdır
        var kiralar = db.Talepler.AsNoTracking().Where(t => t.Durum == TalepDurumu.Kabul && t.IlanId != null)
            .Select(t => new { Ilan = t.IlanId!.Value, t.Baslangic, t.Bitis }).ToList().ToLookup(t => t.Ilan);
        foreach (var ilan in ilanlar)
        {
            if (kiralar[ilan.Id].Where(k => k.Baslangic <= bugun).MinBy(k => k.Bitis) is not { } kira) continue;
            ilan.Kirada = true;
            if (kira.Bitis < bugun) continue; // araç dönmedi, ne zaman döneceği bilinmiyor
            var bosalma = kira.Bitis;
            foreach (var sonraki in kiralar[ilan.Id].OrderBy(k => k.Baslangic)) // döndüğü gün başkasına veriliyorsa araç yine doludur
                if (sonraki.Baslangic <= bosalma && sonraki.Bitis > bosalma) bosalma = sonraki.Bitis;
            ilan.BosalacagiGun = bosalma;
        }
        return ilanlar;
    }

    public void Kaydet(Ilan ilan, Hesap yapan, byte[]? yeniFotograf = null)
    {
        if (ilan.Hatalar().FirstOrDefault() is { Mesaj: not null } hata) throw new KayitHatasi(hata.Mesaj);
        Ilan kayit = null!;
        Yaz(db =>
        {
            // Onay bu sırada kaldırılmış olabilir, bu yüzden veritabanındaki son duruma bakılır
            if (!db.Hesaplar.OfType<KurumHesabi>().Any(k => k.Id == yapan.Id && k.Onayli)) throw new KayitHatasi("İlan vermek için kurum hesabının onaylı olması gerekir.");
            if (ilan.Id == 0) kayit = db.Ilanlar.Add(new Ilan { KurumId = yapan.Id }).Entity;
            else
            {
                kayit = db.Ilanlar.SingleOrDefault(i => i.Id == ilan.Id) ?? throw new KayitHatasi("Bu ilan silinmiş.");
                if (kayit.KurumId != yapan.Id) throw new KayitHatasi("Yalnızca kendi ilanını değiştirebilirsin.");
            }
            kayit.AracId = ilan.AracId;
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
            kayit.Koltuk = ilan.Koltuk;
            kayit.Bagaj = ilan.Bagaj;
            kayit.Tuketim = ilan.Tuketim;
            kayit.Beygir = ilan.Beygir;
            kayit.Cekis = ilan.Cekis;
            kayit.Hasar = ilan.Hasar;
            kayit.DonanimListesi = ilan.DonanimListesi;
            kayit.GunlukKm = ilan.GunlukKm;
            kayit.Depozito = ilan.Depozito;
            kayit.EnAzYas = ilan.EnAzYas;
            kayit.EnAzEhliyetYili = ilan.EnAzEhliyetYili;
            if (yeniFotograf is null) return;
            kayit.FotografNo++;
            kayit.Fotograf = db.IlanFotograflari.Find(kayit.Id) ?? new IlanFotografi();
            kayit.Fotograf.Veri = yeniFotograf;
        });
        ilan.Id = kayit.Id;
        ilan.KurumId = kayit.KurumId;
        ilan.FotografNo = kayit.FotografNo;
    }

    public Dictionary<int, ModelIlanlari> ModelIlanlari() => Oku(db =>
        db.Ilanlar.Where(i => i.Yayinda && i.Kurum!.Onayli).Select(i => new { i.AracId, i.Fiyat }).AsEnumerable()
            .GroupBy(i => i.AracId).ToDictionary(g => g.Key, g => new ModelIlanlari(g.Count(), g.Min(i => i.Fiyat))));

    public void Sil(int ilanId, Hesap yapan) => Yaz(db =>
    {
        if (db.Ilanlar.SingleOrDefault(i => i.Id == ilanId) is not { } ilan) return;
        if (ilan.KurumId != yapan.Id && !yapan.AraclariYonetebilir) throw new KayitHatasi("Yalnızca kendi ilanını silebilirsin.");
        db.Ilanlar.Remove(ilan);
    });

    public byte[]? Fotograf(int ilanId) => Oku(db => db.IlanFotograflari.AsNoTracking().FirstOrDefault(f => f.IlanId == ilanId)?.Veri);

    public Ilan? Getir(int ilanId) => Oku(db => KiradaOlanlar(db, db.Ilanlar.AsNoTracking().Include(i => i.Kurum).Where(i => i.Id == ilanId).ToList()).SingleOrDefault());

    public void GoruntulendiSay(int ilanId) =>
        Yaz(db => db.Ilanlar.Where(i => i.Id == ilanId).ExecuteUpdate(s => s.SetProperty(i => i.Goruntulenme, i => (i.Goruntulenme ?? 0) + 1)));

    public List<string> Donanimlar(int aracId) => Oku(db =>
        db.Ilanlar.Where(i => i.AracId == aracId && i.Donanim != "").Select(i => i.Donanim).Distinct().OrderBy(d => d).ToList());
}
