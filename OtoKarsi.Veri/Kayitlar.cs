using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Veri;

public interface IAracKayitlari
{
    List<Arac> Hepsi();
    /// <summary>Id 0 ise yeni araç ekler, değilse var olanı günceller.</summary>
    void Kaydet(Arac arac);
    void Sil(int id);
}

public interface IHesapKayitlari
{
    bool YoneticiVarMi();
    /// <summary>Kullanıcı adı alınmışsa HesapHatasi verir.</summary>
    void Ekle(Hesap hesap);
    /// <summary>Ad ya da şifre yanlışsa null döner.</summary>
    Hesap? GirisYap(string kullaniciAdi, string sifre);
    Hesap? Getir(int id);
    List<KurumHesabi> Kurumlar();
    List<KullaniciHesabi> Kullanicilar();
    void KurumOnayla(int kurumId, bool onay);
    /// <summary>Kurumun haritadaki yerini kaydeder. Yer Türkiye dışındaysa HesapHatasi verir.</summary>
    void KonumKaydet(int kurumId, Konum konum);
    /// <summary>Kurumun adını, telefonunu ve tanıtım bilgilerini kaydeder.</summary>
    void KurumBilgisiKaydet(KurumHesabi kurum);
    /// <summary>Google hesabına bağlı kullanıcıyı bulur, yoksa açar.</summary>
    KullaniciHesabi GoogleIleGir(string googleKimlik, string adSoyad);
    /// <summary>Hesabın sahibi kendi şifresini değiştirir. Eski şifre yanlışsa HesapHatasi verir.</summary>
    void SifreDegistir(int hesapId, string eski, string yeni);
    /// <summary>Şifresini unutan kurum ya da kullanıcıya yönetici yeni şifre verir. Yönetici şifresi bu yoldan değişmez.</summary>
    void SifreVer(int hesapId, string yeni, Hesap veren);
}

public interface IAyarKayitlari
{
    string? Oku(string anahtar);
    void Yaz(string anahtar, string deger);
}

/// <summary>Kayıt sınıflarının ortak yanı: her iş için kısa ömürlü bir veritabanı bağlamı açar.</summary>
public abstract class Kayitlar(Func<OtoKarsiBaglami> ac)
{
    protected T Oku<T>(Func<OtoKarsiBaglami, T> is_)
    {
        try { return Dene(is_); }
        catch (Exception hata) when (BaglantiHatasi.Cevir(hata) is not null) { } // uzun süre boş duran bağlantı kopmuş olabilir, bir kez daha denenir
        try { return Dene(is_); }
        catch (Exception hata) when (BaglantiHatasi.Cevir(hata) is { } anlasilir) { throw anlasilir; }
    }

    /// <summary>Okumanın tersine yeniden denenmez: ilk deneme yazılmış olabilir, kayıt iki kez eklenmesin.</summary>
    protected void Yaz(Action<OtoKarsiBaglami> is_)
    {
        try
        {
            Dene(db =>
            {
                is_(db);
                return db.SaveChanges();
            });
        }
        catch (Exception hata) when (BaglantiHatasi.Cevir(hata) is { } anlasilir) { throw anlasilir; }
    }

    private T Dene<T>(Func<OtoKarsiBaglami, T> is_)
    {
        using var db = ac();
        return is_(db);
    }
}

public class AracKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IAracKayitlari
{
    public List<Arac> Hepsi() => Oku(db => db.Araclar.AsNoTracking().Include(a => a.Marka).Include(a => a.Yakitlar)
        .AsSplitQuery().OrderBy(a => a.Id).AsEnumerable().Select(AracYap).ToList());

    public void Kaydet(Arac arac)
    {
        AracKaydi kayit = null!;
        Yaz(db =>
        {
            kayit = arac.Id == 0
                ? db.Araclar.Add(new AracKaydi()).Entity
                : db.Araclar.Include(a => a.Yakitlar).Single(a => a.Id == arac.Id);
            Doldur(db, kayit, arac);
        });
        arac.Id = kayit.Id;
    }

    public void Sil(int id) => Yaz(db =>
    {
        if (db.Ilanlar.IgnoreQueryFilters().Any(i => i.AracId == id)) throw new KayitHatasi("Bu modelin ilanları var, bu yüzden silinemez.");
        db.Araclar.Remove(db.Araclar.Single(a => a.Id == id));
    });

    /// <summary>Hazır listeyi tek seferde ekler.</summary>
    internal static void TopluEkle(OtoKarsiBaglami db, IEnumerable<Arac> araclar)
    {
        foreach (var arac in araclar) Doldur(db, db.Araclar.Add(new AracKaydi()).Entity, arac);
    }

    private static void Doldur(OtoKarsiBaglami db, AracKaydi k, Arac a)
    {
        k.Marka = db.Markalar.Local.FirstOrDefault(m => m.Ad == a.Marka) ?? db.Markalar.FirstOrDefault(m => m.Ad == a.Marka)
            ?? db.Markalar.Add(new MarkaKaydi { Ad = a.Marka, Logo = a.Logo }).Entity;
        k.Marka.Ulke = a.Ulke;
        k.Yakitlar = a.Yakitlar.Distinct().Select(ad => db.Yakitlar.Local.FirstOrDefault(y => y.Ad == ad)
            ?? db.Yakitlar.FirstOrDefault(y => y.Ad == ad) ?? db.Yakitlar.Add(new YakitKaydi { Ad = ad }).Entity).ToList();
        k.Model = a.Model;
        k.Kasa = a.Kasa;
        k.Fiyat = a.Fiyat;
        k.Beygir = a.Beygir;
        k.SifirYuz = a.SifirYuz;
        k.Menzil = a.Menzil;
        k.UretimYeri = a.UretimYeri;
        k.Resim = a.Resim;
        k.FotografKunyesi = a.FotografKunyesi;
    }

    private static Arac AracYap(AracKaydi k) => new()
    {
        Id = k.Id, Marka = k.Marka.Ad, Ulke = k.Marka.Ulke, Logo = k.Marka.Logo, Model = k.Model, Kasa = k.Kasa,
        Yakitlar = k.Yakitlar.OrderBy(y => y.Id).Select(y => y.Ad).ToList(), Fiyat = k.Fiyat, Beygir = k.Beygir, SifirYuz = k.SifirYuz,
        Menzil = k.Menzil, UretimYeri = k.UretimYeri, Resim = k.Resim, FotografKunyesi = k.FotografKunyesi
    };
}

public class HesapKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IHesapKayitlari
{
    public bool YoneticiVarMi() => Oku(db => db.Hesaplar.OfType<YoneticiHesabi>().Any());

    public void Ekle(Hesap hesap) => Yaz(db =>
    {
        if (hesap is KurumHesabi kurum && !TelefonKurali.Gecerli(kurum.Telefon)) throw new HesapHatasi(TelefonKurali.Uyari);
        if (db.Hesaplar.Any(h => h.Anahtar == hesap.Anahtar)) throw new HesapHatasi("Bu kullanıcı adı alınmış, başka bir ad dene.");
        db.Hesaplar.Add(hesap);
    });

    public Hesap? GirisYap(string kullaniciAdi, string sifre)
    {
        var anahtar = Hesap.AnahtarYap(kullaniciAdi);
        var hesap = Oku(db => db.Hesaplar.AsNoTracking().FirstOrDefault(h => h.Anahtar == anahtar));
        return hesap?.SifreDogruMu(sifre) == true ? hesap : null;
    }

    public Hesap? Getir(int id) => Oku(db => db.Hesaplar.AsNoTracking().FirstOrDefault(h => h.Id == id));

    public List<KurumHesabi> Kurumlar() =>
        Oku(db => db.Hesaplar.OfType<KurumHesabi>().AsNoTracking().OrderBy(k => k.Onayli).ThenBy(k => k.KayitTarihi).ToList());

    public void KurumOnayla(int kurumId, bool onay) =>
        Yaz(db => db.Hesaplar.OfType<KurumHesabi>().Single(k => k.Id == kurumId).Onayli = onay);

    public void KonumKaydet(int kurumId, Konum konum)
    {
        if (SehirRehberi.IlBul(konum) is null) throw new HesapHatasi("Türkiye içinde bir yer seç.");
        Yaz(db =>
        {
            if (Bul(db, kurumId) is not KurumHesabi kurum) throw new HesapHatasi("Haritaya yalnızca kurumlar yer ekleyebilir.");
            kurum.Enlem = konum.Enlem;
            kurum.Boylam = konum.Boylam;
        });
    }

    public void KurumBilgisiKaydet(KurumHesabi kurum)
    {
        if (kurum.Unvan.Trim() == "") throw new HesapHatasi("Kurum adını yaz.");
        if (!TelefonKurali.Gecerli(kurum.Telefon)) throw new HesapHatasi(TelefonKurali.Uyari);
        if (kurum.Sehir == "") throw new HesapHatasi("Şehir seç.");
        Yaz(db =>
        {
            if (Bul(db, kurum.Id) is not KurumHesabi kayit) throw new HesapHatasi("Bu hesap artık yok.");
            kayit.Unvan = kurum.Unvan.Trim();
            kayit.Telefon = kurum.Telefon.Trim();
            kayit.Sehir = kurum.Sehir;
            kayit.Adres = kurum.Adres?.Trim();
            kayit.CalismaSaatleri = kurum.CalismaSaatleri?.Trim();
            kayit.Hakkinda = kurum.Hakkinda?.Trim();
        });
    }

    public KullaniciHesabi GoogleIleGir(string googleKimlik, string adSoyad)
    {
        if (string.IsNullOrWhiteSpace(googleKimlik)) throw new HesapHatasi("Google hesap bilgisi gelmedi, yeniden dene.");
        KullaniciHesabi hesap = null!;
        Yaz(db =>
        {
            if (db.Hesaplar.OfType<KullaniciHesabi>().FirstOrDefault(k => k.GoogleKimlik == googleKimlik) is { } eski)
            {
                hesap = eski;
                return;
            }
            hesap = new KullaniciHesabi { AdSoyad = string.IsNullOrWhiteSpace(adSoyad) ? "Google kullanıcısı" : adSoyad.Trim(), GoogleKimlik = googleKimlik };
            // Bu hesaba şifreyle girilmez: kimsenin bilmediği rastgele bir şifre konur
            hesap.GirisBilgisiVer("google-" + googleKimlik, Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            db.Hesaplar.Add(hesap);
        });
        return hesap;
    }

    public List<KullaniciHesabi> Kullanicilar() =>
        Oku(db => db.Hesaplar.OfType<KullaniciHesabi>().AsNoTracking().OrderByDescending(k => k.KayitTarihi).ToList());

    public void SifreDegistir(int hesapId, string eski, string yeni) => Yaz(db =>
    {
        var hesap = Bul(db, hesapId);
        if (!hesap.SifreDogruMu(eski)) throw new HesapHatasi("Şu anki şifren yanlış.");
        hesap.SifreYenile(yeni);
    });

    public void SifreVer(int hesapId, string yeni, Hesap veren)
    {
        if (!veren.AraclariYonetebilir) throw new HesapHatasi("Yeni şifreyi yalnızca yönetici verebilir.");
        Yaz(db =>
        {
            var hesap = Bul(db, hesapId);
            if (hesap is YoneticiHesabi) throw new HesapHatasi("Yönetici şifresini yalnızca sahibi değiştirebilir.");
            hesap.SifreYenile(yeni);
        });
    }

    private static Hesap Bul(OtoKarsiBaglami db, int id) =>
        db.Hesaplar.FirstOrDefault(h => h.Id == id) ?? throw new HesapHatasi("Bu hesap artık yok.");
}

public class AyarKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), IAyarKayitlari
{
    string? IAyarKayitlari.Oku(string anahtar) => Oku(db => db.Ayarlar.Find(anahtar)?.Deger);

    public void Yaz(string anahtar, string deger) => Yaz(db =>
    {
        if (db.Ayarlar.Find(anahtar) is { } ayar) ayar.Deger = deger;
        else db.Ayarlar.Add(new AyarKaydi { Anahtar = anahtar, Deger = deger });
    });
}
