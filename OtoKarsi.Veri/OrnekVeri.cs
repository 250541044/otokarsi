using System.Security.Cryptography;

namespace OtoKarsi.Veri;

/// <summary>Programı ilk kez açan kişi boş ilan sayfası görmesin diye örnek kurumlar, ilanlar, talepler ve mesajlar ekler.</summary>
public static class OrnekVeri
{
    public const string Musteri = "ornek-musteri", RentACar = "ornek-rentacar", Galeri = "ornek-galeri";
    private const string SifreHarfleri = "abcdefghjkmnpqrstuvwxyz23456789"; // birbirine benzeyen l, 1, o ve 0 yok
    public const string Not = "Bu bir örnek ilandır, gerçek bir araç değildir.";

    /// <summary>Yalnızca bu bilgisayarın dosyasına ve bir kez eklenir. Ortak veritabanındaki gerçek ilanlara örnek karışmaz.</summary>
    public static bool Yuklenebilir(Veritabani db) => !db.Ortak && db.Hesaplar.Kurumlar().All(k => k.KullaniciAdi is not (Galeri or RentACar));

    /// <summary>Örnekleri ekler ve üç örnek hesabın ortak şifresini döndürür. Şifre her bilgisayarda rastgele üretilir, kodda yazmaz.</summary>
    public static string Yukle(Veritabani db, AracDeposu araclar)
    {
        if (!Yuklenebilir(db)) throw new KayitHatasi("Örnek veri daha önce yüklenmiş.");
        var sifre = RandomNumberGenerator.GetString(SifreHarfleri, 8);
        var kiralama = KurumEkle(db, RentACar, sifre, "Örnek Rent a Car", KurumTuru.RentACar, "Her gün 08.00 - 20.00");
        var galeri = KurumEkle(db, Galeri, sifre, "Örnek Galeri", KurumTuru.Galeri, "Pazar hariç 09.00 - 19.00");
        var musteri = new KullaniciHesabi { AdSoyad = "Örnek Müşteri" };
        musteri.GirisBilgisiVer(Musteri, sifre);
        db.Hesaplar.Ekle(musteri);

        // Yönetici katalogdan bir modeli silmişse o ilan atlanır
        var kiraliklar = Kiraliklar.Select(i => IlanEkle(db, araclar, kiralama, i.Model, i.Ilan())).OfType<Ilan>().ToList();
        var satiliklar = Satiliklar.Select(i => IlanEkle(db, araclar, galeri, i.Model, i.Ilan())).OfType<Ilan>().ToList();
        if (kiraliklar.Count > 1 && satiliklar.Count > 0) HareketEkle(db, musteri, kiralama, kiraliklar, satiliklar[0]);
        return sifre;
    }

    private static KurumHesabi KurumEkle(Veritabani db, string ad, string sifre, string unvan, KurumTuru tur, string saatler)
    {
        var kurum = new KurumHesabi
        {
            Unvan = unvan, KurumTuru = tur, Telefon = "0424 000 00 00", Sehir = "Elazığ", Onayli = true,
            Adres = "Örnek Mahallesi, Elazığ", CalismaSaatleri = saatler, Hakkinda = "Programı denemek için eklenmiş örnek kurumdur."
        };
        kurum.GirisBilgisiVer(ad, sifre);
        db.Hesaplar.Ekle(kurum);
        return kurum;
    }

    private static Ilan? IlanEkle(Veritabani db, AracDeposu araclar, KurumHesabi kurum, string model, Ilan ilan)
    {
        if (araclar.Hepsi.FirstOrDefault(a => a.TamAd == model) is not { } arac) return null;
        ilan.AracId = arac.Id;
        if (!arac.Yakitlar.Contains(ilan.Yakit)) ilan.Yakit = arac.Yakitlar[0];
        ilan.Aciklama = Not;
        db.Ilanlar.Kaydet(ilan, kurum);
        return db.Ilanlar.KurumIlanlari(kurum.Id).MaxBy(i => i.Id);
    }

    /// <summary>Panellerde görülecek talep, puan, favori ve mesaj. Hepsi normal kurallardan geçer.</summary>
    private static void HareketEkle(Veritabani db, KullaniciHesabi musteri, KurumHesabi kiralama, List<Ilan> kiraliklar, Ilan satilik)
    {
        const string telefon = "0555 000 00 00";
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var biten = db.Talepler.Kirala(kiraliklar[0].Id, bugun, bugun.AddDays(3), telefon, "Aracı sabah alabilir miyim?", musteri);
        db.Talepler.Cevapla(biten.Id, true, "Olur, 09.00'da hazır olur.", kiralama);
        db.Talepler.Tamamla(biten.Id, kiralama);
        db.Talepler.Puanla(biten.Id, 5, "Araç temizdi, teslim hızlı oldu.", musteri);
        db.Talepler.Kirala(kiraliklar[1].Id, bugun.AddDays(5), bugun.AddDays(8), telefon, "Bebek koltuğu var mı?", musteri);
        db.Talepler.SatinAl(satilik.Id, satilik.Fiyat * 0.97m, telefon, "", musteri);
        db.Favoriler.Degistir(kiraliklar[1].Id, musteri);
        db.Favoriler.Degistir(satilik.Id, musteri);
        db.Mesajlar.Gonder(musteri, kiralama.Id, "Merhaba, depozitoyu kartla ödeyebilir miyim?");
        db.Mesajlar.Gonder(kiralama, musteri.Id, "Merhaba, evet kartla ödeyebilirsiniz.");
    }

    private static readonly (string Model, Func<Ilan> Ilan)[] Kiraliklar =
    [
        ("Fiat Egea", () => Kiralik(1500, 2024, 41_000, "Benzin", Vites.Manuel, "Beyaz", "Elazığ", 5, 520, 6.1, 95, "Klima", "Bluetooth", "Kış lastiği")),
        ("Dacia Jogger", () => Kiralik(2400, 2024, 32_000, "Benzin", Vites.Manuel, "Gri", "Elazığ", 7, 212, 6.0, 110, "Klima", "Geri görüş kamerası", "ISOFIX", "Kış lastiği")),
        ("Renault Clio", () => Kiralik(1400, 2025, 18_000, "Benzin", Vites.Otomatik, "Kırmızı", "Malatya", 5, 390, 5.3, 90, "Klima", "CarPlay / Android Auto", "Park sensörü")),
        ("Hyundai Tucson", () => Kiralik(3600, 2025, 22_000, "Hibrit", Vites.Otomatik, "Siyah", "Elazığ", 5, 610, 5.9, 215, "Klima", "Navigasyon", "Isıtmalı koltuk", "Kış lastiği")),
        ("Togg T10X", () => Kiralik(3900, 2025, 15_000, "Elektrikli", Vites.Otomatik, "Mavi", "Elazığ", 5, 440, 16.9, 218, "Klima", "Navigasyon", "Geri görüş kamerası")),
        ("Volkswagen Passat", () => Kiralik(4200, 2024, 38_000, "Dizel", Vites.Otomatik, "Lacivert", "Diyarbakır", 5, 690, 5.4, 150, "Klima", "Deri koltuk", "Elektrikli bagaj"))
    ];

    private static readonly (string Model, Func<Ilan> Ilan)[] Satiliklar =
    [
        ("Toyota Corolla", () => Satilik(1_480_000, 2023, 36_000, "Hibrit", Vites.Otomatik, "Beyaz", "Elazığ", 361, 4.4, 140, "Önden çekiş", "Hasarsız", "Klima", "Geri görüş kamerası", "Hız sabitleyici")),
        ("Honda Civic", () => Satilik(1_590_000, 2023, 44_000, "Benzin", Vites.Otomatik, "Siyah", "Elazığ", 512, 6.0, 129, "Önden çekiş", "Boyalı", "Klima", "Sunroof", "Isıtmalı koltuk")),
        ("Dacia Duster", () => Satilik(1_190_000, 2023, 52_000, "Benzin", Vites.Manuel, "Turuncu", "Malatya", 411, 6.6, 150, "4x4", "Hasarsız", "Klima", "Park sensörü", "Kış lastiği")),
        ("Renault Clio", () => Satilik(890_000, 2022, 61_000, "Benzin", Vites.Manuel, "Gri", "Elazığ", 391, 5.2, 90, "Önden çekiş", "Değişen parçalı", "Klima", "Bluetooth")),
        ("Volkswagen Tiguan", () => Satilik(2_050_000, 2022, 58_000, "Benzin", Vites.Otomatik, "Gümüş", "Ankara", 615, 6.9, 150, "Önden çekiş", "Hasarsız", "Klima", "Deri koltuk", "Elektrikli bagaj")),
        ("BMW 3 Serisi", () => Satilik(3_250_000, 2022, 47_000, "Benzin", Vites.Otomatik, "Lacivert", "İstanbul", 480, 6.8, 170, "Arkadan itiş", "Hasarsız", "Klima", "Sunroof", "Deri koltuk", "Navigasyon")),
        ("Tesla Model Y", () => Satilik(1_950_000, 2024, 21_000, "Elektrikli", Vites.Otomatik, "Beyaz", "İstanbul", 854, 15.7, 299, "Arkadan itiş", "Hasarsız", "Klima", "Navigasyon", "Isıtmalı koltuk")),
        ("Fiat Egea", () => Satilik(760_000, 2021, 88_000, "Dizel", Vites.Manuel, "Kırmızı", "Elazığ", 520, 4.6, 130, "Önden çekiş", "Boyalı", "Klima", "Hız sabitleyici"))
    ];

    private static Ilan Kiralik(decimal fiyat, int yil, int km, string yakit, Vites vites, string renk, string sehir, int koltuk, int bagaj, double tuketim, int beygir, params string[] donanimlar) => new()
    {
        Tur = IlanTuru.Kiralik, Fiyat = fiyat, Yil = yil, Kilometre = km, Yakit = yakit, Vites = vites, Renk = renk, Sehir = sehir, Koltuk = koltuk, Bagaj = bagaj,
        Tuketim = tuketim, Beygir = beygir, Cekis = "Önden çekiş", Hasar = "Hasarsız", Donanimlar = donanimlar, GunlukKm = 300, Depozito = 5000, EnAzYas = 21, EnAzEhliyetYili = 1
    };

    private static Ilan Satilik(decimal fiyat, int yil, int km, string yakit, Vites vites, string renk, string sehir, int bagaj, double tuketim, int beygir, string cekis, string hasar, params string[] donanimlar) => new()
    {
        Tur = IlanTuru.Satilik, Fiyat = fiyat, Yil = yil, Kilometre = km, Yakit = yakit, Vites = vites, Renk = renk, Sehir = sehir, Koltuk = 5, Bagaj = bagaj,
        Tuketim = tuketim, Beygir = beygir, Cekis = cekis, Hasar = hasar, Donanimlar = donanimlar
    };
}
