using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace OtoKarsi.Veri;

/// <summary>Kayıtlara ulaşılan yer. Yerel dosya ya da internetteki ortak veritabanı olabilir, ekranlar aradaki farkı bilmez.</summary>
public abstract class Veritabani
{
    private const string KurulumAnahtari = "kurulum";
    private readonly DbContextOptions<OtoKarsiBaglami> _secenekler;

    public IAracKayitlari Araclar { get; }
    public IHesapKayitlari Hesaplar { get; }
    public IIlanKayitlari Ilanlar { get; }
    public IAyarKayitlari Ayarlar { get; }

    /// <summary>İnternetteki ortak veritabanı mı?</summary>
    public abstract bool Ortak { get; }

    protected Veritabani(DbContextOptions<OtoKarsiBaglami> secenekler)
    {
        _secenekler = secenekler;
        Araclar = new AracKayitlari(Ac);
        Hesaplar = new HesapKayitlari(Ac);
        Ilanlar = new IlanKayitlari(Ac);
        Ayarlar = new AyarKayitlari(Ac);
    }

    protected OtoKarsiBaglami Ac() => new(_secenekler);

    /// <summary>İlk kurulumda hazır araç listesini ekler. Yarıda kalmasın diye hepsi tek SaveChanges (tek işlem) ile yazılır.</summary>
    protected static void HazirListeyiYukle(OtoKarsiBaglami db)
    {
        if (db.Ayarlar.Find(KurulumAnahtari) is not null) return;
        AracKayitlari.TopluEkle(db, AracDeposu.HazirListeyiOku());
        db.Ayarlar.Add(new AyarKaydi { Anahtar = KurulumAnahtari, Deger = "1" });
        db.SaveChanges();
    }
}

/// <summary>Programın yanındaki SQLite dosyası. Bu bilgisayarın ayarları hep buradadır; internet yokken kayıtlar için de kullanılır.</summary>
public class YerelVeritabani : Veritabani
{
    public override bool Ortak => false;

    public YerelVeritabani(string dosyaYolu) : base(Secenekler(dosyaYolu))
    {
        using var db = Ac();
        db.Database.EnsureCreated();
        KurumTuruSutunuEkle(db);
        HazirListeyiYukle(db);
    }

    private static DbContextOptions<OtoKarsiBaglami> Secenekler(string dosyaYolu)
    {
        var baglanti = new SqliteConnectionStringBuilder { DataSource = dosyaYolu }.ToString();
        return new DbContextOptionsBuilder<OtoKarsiBaglami>().UseSqlite(baglanti).Options;
    }

    /// <summary>Kurum türü sonradan eklendi. EnsureCreated var olan tabloyu değiştirmez, eski dosyaya sütun burada eklenir.</summary>
    private static void KurumTuruSutunuEkle(OtoKarsiBaglami db)
    {
        var varMi = db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('hesaplar') WHERE name = 'KurumTuru'").Single() > 0;
        if (varMi) return;
        db.Database.ExecuteSqlRaw("ALTER TABLE hesaplar ADD COLUMN KurumTuru TEXT NULL");
        db.Database.ExecuteSqlRaw("UPDATE hesaplar SET KurumTuru = 'Galeri' WHERE tur = 'kurum'");
    }
}

/// <summary>İnternetteki PostgreSQL veritabanı: hesapları ve ilanları bütün bilgisayarlar birlikte görür.</summary>
public class OrtakVeritabani : Veritabani
{
    /// <summary>Tablolar ayrı bir şemada durur; Supabase'in dışarıya açtığı "public" şemasına hesap bilgisi yazılmaz.</summary>
    internal const string Sema = "otokarsi";

    // Aynı anda iki bilgisayar kurulum yapmasın diye alınan kilidin numarası
    private const int KurulumKilidi = 28122026;

    public override bool Ortak => true;

    /// <summary>Bağlanır, tablolar yoksa kurar. Ulaşılamazsa BaglantiHatasi verir.</summary>
    public OrtakVeritabani(string baglanti) : base(new DbContextOptionsBuilder<OtoKarsiBaglami>().UseNpgsql(baglanti).Options)
    {
        try { Kur(); }
        catch (Exception hata) when (BaglantiHatasi.Cevir(hata) is { } anlasilir) { throw anlasilir; }
    }

    private void Kur()
    {
        using var db = Ac();
        using var islem = db.Database.BeginTransaction();
        db.Database.ExecuteSql($"SELECT pg_advisory_xact_lock({KurulumKilidi})");
        // EnsureCreated burada kullanılamaz: Supabase'in kendi tablolarını görüp "zaten kurulmuş" sanıyor
        var kurulu = db.Database.SqlQueryRaw<bool>($"SELECT to_regclass('{Sema}.ayarlar') IS NOT NULL AS \"Value\"").Single();
        if (!kurulu) db.GetService<IRelationalDatabaseCreator>().CreateTables();
        HazirListeyiYukle(db);
        islem.Commit();
    }
}
