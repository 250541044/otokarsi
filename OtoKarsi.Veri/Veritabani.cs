using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Veri;

/// <summary>SQLite veritabanını açar, ilk çalıştırmada tabloları ve hazır araç listesini kurar.</summary>
public class Veritabani
{
    private readonly DbContextOptions<OtoKarsiBaglami> _secenekler;

    public IAracKayitlari Araclar { get; }
    public IHesapKayitlari Hesaplar { get; }
    public IIlanKayitlari Ilanlar { get; }
    public IAyarKayitlari Ayarlar { get; }

    public Veritabani(string dosyaYolu)
    {
        var baglanti = new SqliteConnectionStringBuilder { DataSource = dosyaYolu }.ToString();
        _secenekler = new DbContextOptionsBuilder<OtoKarsiBaglami>().UseSqlite(baglanti).Options;
        Kur();
        Araclar = new AracKayitlari(Ac);
        Hesaplar = new HesapKayitlari(Ac);
        Ilanlar = new IlanKayitlari(Ac);
        Ayarlar = new AyarKayitlari(Ac);
    }

    private OtoKarsiBaglami Ac() => new(_secenekler);

    private void Kur()
    {
        using var db = Ac();
        db.Database.EnsureCreated();
        // Araçlar yarıda kalmadan eklensin diye hepsi tek SaveChanges (tek işlem) ile yazılır
        if (db.Ayarlar.Find("kurulum") is not null) return;
        AracKayitlari.TopluEkle(db, AracDeposu.HazirListeyiOku());
        db.Ayarlar.Add(new AyarKaydi { Anahtar = "kurulum", Deger = "1" });
        db.SaveChanges();
    }
}
