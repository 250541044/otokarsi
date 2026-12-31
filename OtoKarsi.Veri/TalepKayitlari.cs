using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Veri;

public interface ITalepKayitlari
{
    /// <summary>Kiralama talebi. Tutar gün sayısı ile günlük fiyattan hesaplanır.</summary>
    Talep Kirala(int ilanId, DateOnly baslangic, DateOnly bitis, string telefon, string not, Hesap yapan);
    /// <summary>Satın alma talebi. Teklif verilmezse ilandaki fiyat geçerlidir.</summary>
    Talep SatinAl(int ilanId, decimal? teklif, string telefon, string not, Hesap yapan);
    void Cevapla(int talepId, bool kabul, string cevap, Hesap yapan);
    void IptalEt(int talepId, Hesap yapan);
    void Tamamla(int talepId, Hesap yapan);
    void Puanla(int talepId, int puan, string yorum, Hesap yapan);
    List<Talep> KullanicininTalepleri(int kullaniciId);
    List<Talep> KurumunTalepleri(int kurumId);
    /// <summary>Aracın kabul edilmiş kiralamalarla dolu olduğu, henüz bitmemiş tarihler.</summary>
    List<(DateOnly Baslangic, DateOnly Bitis)> DoluTarihler(int ilanId);
    void CevaplariGorulduYap(int kullaniciId);
    List<Degerlendirme> Yorumlar(int kurumId);
    KurumPuani? Puan(int kurumId);
    KurumOzeti Ozet(int kurumId);
    /// <summary>Menüdeki sayı: kurumda bekleyen talepler, müşteride görülmemiş cevaplar; ikisinde de okunmamış mesajlar.</summary>
    int BildirimSayisi(Hesap hesap);
}

public class TalepKayitlari(Func<OtoKarsiBaglami> ac) : Kayitlar(ac), ITalepKayitlari
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    public Talep Kirala(int ilanId, DateOnly baslangic, DateOnly bitis, string telefon, string not, Hesap yapan) =>
        Ekle(ilanId, IlanTuru.Kiralik, telefon, not, yapan, (db, ilan, talep) =>
        {
            if (baslangic < Bugun) throw new KayitHatasi("Başlangıç günü geçmişte olamaz.");
            var gun = Talep.GunSayisi(baslangic, bitis);
            if (gun < 1) throw new KayitHatasi("Bitiş günü başlangıçtan sonra olmalı.");
            if (gun > Talep.EnUzunKiralama) throw new KayitHatasi($"En fazla {Talep.EnUzunKiralama} gün kiralanabilir.");
            BosMu(db, ilan.Id, baslangic, bitis);
            talep.Baslangic = baslangic;
            talep.Bitis = bitis;
            talep.Tutar = gun * ilan.Fiyat;
        });

    public Talep SatinAl(int ilanId, decimal? teklif, string telefon, string not, Hesap yapan) =>
        Ekle(ilanId, IlanTuru.Satilik, telefon, not, yapan, (_, ilan, talep) =>
        {
            if (teklif is <= 0) throw new KayitHatasi("Teklif 0'dan büyük olmalı.");
            if (teklif > ilan.Fiyat) throw new KayitHatasi("Teklif ilandaki fiyattan yüksek olamaz.");
            talep.Tutar = teklif ?? ilan.Fiyat;
        });

    private Talep Ekle(int ilanId, IlanTuru tur, string telefon, string not, Hesap yapan, Action<OtoKarsiBaglami, Ilan, Talep> doldur)
    {
        if (yapan is not KullaniciHesabi) throw new KayitHatasi("Talebi yalnızca kullanıcı hesabı gönderebilir.");
        if (telefon.Count(char.IsDigit) != 11) throw new KayitHatasi("Telefonu 11 hane olarak yaz.");
        Talep talep = null!;
        Yaz(db =>
        {
            var ilan = db.Ilanlar.SingleOrDefault(i => i.Id == ilanId && i.Yayinda && i.Kurum!.Onayli)
                ?? throw new KayitHatasi("Bu ilan artık yayında değil.");
            if (ilan.Tur != tur) throw new KayitHatasi(tur == IlanTuru.Kiralik ? "Bu araç kiralık değil." : "Bu araç satılık değil.");
            if (db.Talepler.Any(t => t.IlanId == ilanId && t.KullaniciId == yapan.Id && t.Durum == TalepDurumu.Bekliyor))
                throw new KayitHatasi("Bu ilan için cevap bekleyen bir talebin var. Hesabım sayfasından görebilirsin.");
            var arac = db.Araclar.Include(a => a.Marka).Single(a => a.Id == ilan.AracId);
            talep = new Talep
            {
                IlanId = ilanId, KullaniciId = yapan.Id, KurumId = ilan.KurumId, Tur = tur, Telefon = telefon.Trim(), Not = not.Trim(),
                Baslik = $"{arac.Marka.Ad} {arac.Model} · {ilan.Yil} · {ilan.Renk}"
            };
            doldur(db, ilan, talep);
            db.Talepler.Add(talep);
            db.Hesaplar.OfType<KullaniciHesabi>().Single(k => k.Id == yapan.Id).CepTelefonu = talep.Telefon; // sonraki talepte hazır gelir
        });
        return talep;
    }

    private static void BosMu(OtoKarsiBaglami db, int ilanId, DateOnly baslangic, DateOnly bitis)
    {
        var dolu = db.Talepler.AsNoTracking().Where(t => t.IlanId == ilanId && t.Durum == TalepDurumu.Kabul && t.Baslangic < bitis && t.Bitis > baslangic)
            .OrderBy(t => t.Baslangic).FirstOrDefault();
        if (dolu is not null) throw new KayitHatasi($"Araç {dolu.TarihAraligi} arasında dolu. Başka tarih seç.");
    }

    public void Cevapla(int talepId, bool kabul, string cevap, Hesap yapan) => Yaz(db =>
    {
        var talep = KurumunTalebi(db, talepId, yapan);
        if (talep.Durum != TalepDurumu.Bekliyor) throw new KayitHatasi("Bu talep zaten cevaplanmış ya da iptal edilmiş.");
        if (kabul)
        {
            var ilan = db.Ilanlar.SingleOrDefault(i => i.Id == talep.IlanId) ?? throw new KayitHatasi("Bu ilan silinmiş, talep kabul edilemez.");
            if (talep.Tur == IlanTuru.Kiralik) BosMu(db, ilan.Id, talep.Baslangic!.Value, talep.Bitis!.Value);
            else
            {
                if (ilan.Satildi == true) throw new KayitHatasi("Bu araç başka bir alıcıya ayrılmış.");
                // Araç tek: ilan yayından kalkar, öbür alıcılara haber gider
                ilan.Yayinda = false;
                ilan.Satildi = true;
                foreach (var diger in db.Talepler.Where(t => t.IlanId == ilan.Id && t.Id != talep.Id && t.Durum == TalepDurumu.Bekliyor))
                {
                    diger.Durum = TalepDurumu.Red;
                    diger.Cevap = "Araç başka bir alıcıya ayrıldı.";
                    diger.Goruldu = false;
                }
            }
        }
        talep.Durum = kabul ? TalepDurumu.Kabul : TalepDurumu.Red;
        talep.Cevap = cevap.Trim();
        talep.Goruldu = false;
    });

    public void IptalEt(int talepId, Hesap yapan) => Yaz(db =>
    {
        var talep = db.Talepler.SingleOrDefault(t => t.Id == talepId) ?? throw new KayitHatasi("Bu talep artık yok.");
        if (talep.KullaniciId != yapan.Id && talep.KurumId != yapan.Id) throw new KayitHatasi("Yalnızca kendi talebini iptal edebilirsin.");
        if (!talep.IptalEdilebilir) throw new KayitHatasi("Bu talep artık iptal edilemez.");
        if (talep.Durum == TalepDurumu.Kabul && talep.Tur == IlanTuru.Satilik && db.Ilanlar.SingleOrDefault(i => i.Id == talep.IlanId) is { } ilan)
        {
            ilan.Yayinda = true; // satış olmadı, araç yeniden ilanda
            ilan.Satildi = null;
        }
        talep.Durum = TalepDurumu.Iptal;
        talep.Goruldu = talep.KullaniciId == yapan.Id;
    });

    public void Tamamla(int talepId, Hesap yapan) => Yaz(db =>
    {
        var talep = KurumunTalebi(db, talepId, yapan);
        if (talep.Durum != TalepDurumu.Kabul) throw new KayitHatasi("Yalnızca kabul edilen talep tamamlanabilir.");
        talep.Durum = TalepDurumu.Tamamlandi;
        talep.Goruldu = false;
    });

    public void Puanla(int talepId, int puan, string yorum, Hesap yapan) => Yaz(db =>
    {
        if (puan is < 1 or > 5) throw new KayitHatasi("1 ile 5 arasında puan ver.");
        var talep = db.Talepler.Include(t => t.Degerlendirme).Include(t => t.Kullanici).SingleOrDefault(t => t.Id == talepId && t.KullaniciId == yapan.Id)
            ?? throw new KayitHatasi("Yalnızca kendi talebini puanlayabilirsin.");
        if (talep.Degerlendirme is not null) throw new KayitHatasi("Bu talep için zaten puan verdin.");
        if (!talep.Puanlanabilir) throw new KayitHatasi("Puan vermek için işin tamamlanması gerekir.");
        // Yorumu herkes görür, soyadın yalnızca ilk harfi yazılır
        var ad = talep.Kullanici!.AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        talep.Degerlendirme = new Degerlendirme
        {
            KurumId = talep.KurumId, Puan = puan, Yorum = yorum.Trim(), Yazan = ad.Length > 1 ? $"{ad[0]} {ad[^1][0]}." : ad.FirstOrDefault() ?? ""
        };
    });

    private static Talep KurumunTalebi(OtoKarsiBaglami db, int talepId, Hesap yapan) =>
        db.Talepler.SingleOrDefault(t => t.Id == talepId && t.KurumId == yapan.Id) ?? throw new KayitHatasi("Bu talep senin kurumuna gelmemiş.");

    public List<Talep> KullanicininTalepleri(int kullaniciId) => Listele(t => t.KullaniciId == kullaniciId);
    public List<Talep> KurumunTalepleri(int kurumId) => Listele(t => t.KurumId == kurumId);

    /// <summary>Cevap bekleyenler başta, sonra en yeniler.</summary>
    private List<Talep> Listele(System.Linq.Expressions.Expression<Func<Talep, bool>> kosul) => Oku(db =>
        db.Talepler.AsNoTracking().Include(t => t.Kullanici).Include(t => t.Kurum).Include(t => t.Degerlendirme).Where(kosul).AsEnumerable()
            .OrderByDescending(t => t.Durum == TalepDurumu.Bekliyor).ThenByDescending(t => t.Tarih).ToList());

    public List<(DateOnly, DateOnly)> DoluTarihler(int ilanId)
    {
        var bugun = Bugun;
        return Oku(db => db.Talepler.AsNoTracking().Where(t => t.IlanId == ilanId && t.Durum == TalepDurumu.Kabul && t.Bitis > bugun)
            .OrderBy(t => t.Baslangic).AsEnumerable().Select(t => (t.Baslangic!.Value, t.Bitis!.Value)).ToList());
    }

    public void CevaplariGorulduYap(int kullaniciId) =>
        Yaz(db => db.Talepler.Where(t => t.KullaniciId == kullaniciId && !t.Goruldu).ExecuteUpdate(s => s.SetProperty(t => t.Goruldu, true)));

    public List<Degerlendirme> Yorumlar(int kurumId) =>
        Oku(db => db.Degerlendirmeler.AsNoTracking().Where(d => d.KurumId == kurumId).OrderByDescending(d => d.Tarih).ToList());

    public KurumPuani? Puan(int kurumId) => Oku(db =>
    {
        var puanlar = db.Degerlendirmeler.Where(d => d.KurumId == kurumId).Select(d => d.Puan).ToList();
        return puanlar.Count == 0 ? null : new KurumPuani(puanlar.Average(), puanlar.Count);
    });

    public KurumOzeti Ozet(int kurumId) => Oku(db =>
    {
        var ilanlar = db.Ilanlar.Where(i => i.KurumId == kurumId).Select(i => new { i.Yayinda, i.Goruntulenme }).ToList();
        var talepler = db.Talepler.AsNoTracking().Where(t => t.KurumId == kurumId).ToList();
        var puanlar = db.Degerlendirmeler.Where(d => d.KurumId == kurumId).Select(d => d.Puan).ToList();
        var buAy = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var aylar = Enumerable.Range(0, 6).Select(i => buAy.AddMonths(i - 5)).Select(ay =>
        {
            var oAy = talepler.Where(t => t.Tarih.ToLocalTime() is var z && z.Year == ay.Year && z.Month == ay.Month).ToList();
            return (ay.ToString("MMM yyyy", Turkce), oAy.Count(t => t.Tur == IlanTuru.Kiralik), oAy.Count(t => t.Tur == IlanTuru.Satilik));
        }).ToList();
        return new KurumOzeti(ilanlar.Count, ilanlar.Count(i => i.Yayinda), ilanlar.Sum(i => i.Goruntulenme ?? 0),
            db.Favoriler.Count(f => f.Ilan!.KurumId == kurumId), talepler.Count(t => t.Durum == TalepDurumu.Bekliyor),
            db.Mesajlar.Count(m => m.KurumId == kurumId && !m.KurumYazdi && !m.Okundu),
            talepler.Where(t => t.Durum == TalepDurumu.Tamamlandi).Sum(t => t.Tutar), puanlar.Count == 0 ? null : puanlar.Average(), puanlar.Count, aylar);
    });

    public int BildirimSayisi(Hesap hesap) => Oku(db => hesap switch
    {
        KurumHesabi => db.Talepler.Count(t => t.KurumId == hesap.Id && t.Durum == TalepDurumu.Bekliyor)
            + db.Mesajlar.Count(m => m.KurumId == hesap.Id && !m.KurumYazdi && !m.Okundu),
        KullaniciHesabi => db.Talepler.Count(t => t.KullaniciId == hesap.Id && !t.Goruldu)
            + db.Mesajlar.Count(m => m.KullaniciId == hesap.Id && m.KurumYazdi && !m.Okundu),
        _ => 0
    });
}
