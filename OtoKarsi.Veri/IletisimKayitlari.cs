using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Veri;

public interface IFavoriKayitlari
{
    HashSet<int> Numaralar(int kullaniciId);
    /// <summary>Kullanıcının favori ilanları, yayından kalkanlar da dahil.</summary>
    List<Ilan> Ilanlar(int kullaniciId);
    /// <summary>Favoriyse çıkarır, değilse ekler. Son durumu döner.</summary>
    bool Degistir(int ilanId, Hesap yapan);
    /// <summary>Kurumun ilanlarının kaç kişinin favorisinde olduğu.</summary>
    Dictionary<int, int> Sayilar(int kurumId);
}

public class FavoriKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IFavoriKayitlari
{
    public HashSet<int> Numaralar(int kullaniciId) => Oku(db => db.Favoriler.Where(f => f.KullaniciId == kullaniciId).Select(f => f.IlanId).ToHashSet());

    public List<Ilan> Ilanlar(int kullaniciId) => Oku(db =>
        IlanKayitlari.KiradaOlanlar(db, db.Favoriler.AsNoTracking().Where(f => f.KullaniciId == kullaniciId && f.Ilan!.Kurum!.Onayli).Include(f => f.Ilan!.Kurum).AsEnumerable()
            .Select(f => f.Ilan!).OrderByDescending(i => i.Tarih).ToList()));

    public bool Degistir(int ilanId, Hesap yapan)
    {
        if (yapan is not KullaniciHesabi) throw new KayitHatasi("Favorileri yalnızca kullanıcı hesabı kullanabilir.");
        var eklendi = false;
        Yaz(db =>
        {
            if (db.Favoriler.Find(yapan.Id, ilanId) is { } eski)
            {
                db.Favoriler.Remove(eski);
                return;
            }
            if (!db.Ilanlar.Any(i => i.Id == ilanId)) throw new KayitHatasi("Bu ilan silinmiş.");
            db.Favoriler.Add(new Favori { KullaniciId = yapan.Id, IlanId = ilanId });
            eklendi = true;
        });
        return eklendi;
    }

    public Dictionary<int, int> Sayilar(int kurumId) => Oku(db =>
        db.Favoriler.Where(f => f.Ilan!.KurumId == kurumId).GroupBy(f => f.IlanId).Select(g => new { g.Key, Sayi = g.Count() }).ToDictionary(g => g.Key, g => g.Sayi));
}

public interface IMesajKayitlari
{
    /// <summary>Gönderen kullanıcıysa kuruma, kurumsa kullanıcıya yazar.</summary>
    /// <param name="konu">Mesaj bir ilan hakkındaysa o ilan.</param>
    void Gonder(Hesap gonderen, int aliciId, string metin, Ilan? konu = null);
    List<Konusma> Konusmalar(Hesap hesap);
    /// <summary>İki taraf arasındaki yazışma, eskiden yeniye. Karşı tarafın yazdıkları okundu olur.</summary>
    List<Mesaj> Ac(Hesap hesap, int karsiId);
    int OkunmamisSayisi(Hesap hesap);
}

public class MesajKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IMesajKayitlari
{
    public void Gonder(Hesap gonderen, int aliciId, string metin, Ilan? konu = null)
    {
        metin = metin.Trim();
        if (metin == "") throw new KayitHatasi("Boş mesaj gönderilemez.");
        if (metin.Length > Mesaj.EnUzun) throw new KayitHatasi($"Mesaj en fazla {Mesaj.EnUzun} karakter olabilir.");
        if (gonderen is not (KullaniciHesabi or KurumHesabi)) throw new KayitHatasi("Yönetici hesabıyla mesaj gönderilemez.");
        var kurumYazdi = gonderen is KurumHesabi;
        Yaz(db =>
        {
            var alici = db.Hesaplar.SingleOrDefault(h => h.Id == aliciId);
            if (kurumYazdi)
            {
                if (alici is not KullaniciHesabi) throw new KayitHatasi("Bu hesap artık yok.");
                // Kurumlar tanımadıkları kişilere yazamaz: önce müşteri yazmış ya da talep göndermiş olmalı
                if (!db.Mesajlar.Any(m => m.KurumId == gonderen.Id && m.KullaniciId == aliciId) && !db.Talepler.Any(t => t.KurumId == gonderen.Id && t.KullaniciId == aliciId))
                    throw new KayitHatasi("Yalnızca sana yazan ya da talep gönderen müşterilere mesaj yazabilirsin.");
            }
            else if (alici is not KurumHesabi { Onayli: true }) throw new KayitHatasi("Bu kurum artık mesaj almıyor.");
            db.Mesajlar.Add(new Mesaj
            {
                KullaniciId = kurumYazdi ? aliciId : gonderen.Id, KurumId = kurumYazdi ? gonderen.Id : aliciId, KurumYazdi = kurumYazdi, Metin = metin,
                IlanId = konu?.Id, Konu = konu is null ? "" : $"{db.Araclar.Where(a => a.Id == konu.AracId).Select(a => a.Marka.Ad + " " + a.Model).SingleOrDefault()} · {konu.Yil} · {konu.FiyatMetni}"
            });
        });
    }

    public List<Konusma> Konusmalar(Hesap hesap)
    {
        var kurum = hesap is KurumHesabi;
        return Oku(db => db.Mesajlar.AsNoTracking().Include(m => m.Kullanici).Include(m => m.Kurum)
            .Where(m => kurum ? m.KurumId == hesap.Id : m.KullaniciId == hesap.Id).AsEnumerable()
            .GroupBy(m => kurum ? m.KullaniciId : m.KurumId).Select(g =>
            {
                var son = g.MaxBy(m => m.Id)!;
                return new Konusma(g.Key, kurum ? son.Kullanici!.AdSoyad : son.Kurum!.Unvan, son.Metin.ReplaceLineEndings(" "), son.Tarih,
                    g.Count(m => m.KurumYazdi != kurum && !m.Okundu), son.KurumYazdi == kurum);
            }).OrderByDescending(k => k.Tarih).ToList());
    }

    public int OkunmamisSayisi(Hesap hesap) => Oku(db => hesap switch
    {
        KurumHesabi => db.Mesajlar.Count(m => m.KurumId == hesap.Id && !m.KurumYazdi && !m.Okundu),
        KullaniciHesabi => db.Mesajlar.Count(m => m.KullaniciId == hesap.Id && m.KurumYazdi && !m.Okundu),
        _ => 0
    });

    public List<Mesaj> Ac(Hesap hesap, int karsiId)
    {
        var kurum = hesap is KurumHesabi;
        var (kullaniciId, kurumId) = kurum ? (karsiId, hesap.Id) : (hesap.Id, karsiId);
        Yaz(db => db.Mesajlar.Where(m => m.KullaniciId == kullaniciId && m.KurumId == kurumId && m.KurumYazdi != kurum && !m.Okundu)
            .ExecuteUpdate(s => s.SetProperty(m => m.Okundu, true)));
        return Oku(db => db.Mesajlar.AsNoTracking().Where(m => m.KullaniciId == kullaniciId && m.KurumId == kurumId).OrderBy(m => m.Id).ToList());
    }
}
