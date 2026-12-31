using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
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
    public ITalepKayitlari Talepler { get; }
    public IFavoriKayitlari Favoriler { get; }
    public IMesajKayitlari Mesajlar { get; }
    public IAyarKayitlari Ayarlar { get; }

    /// <summary>İnternetteki ortak veritabanı mı?</summary>
    public abstract bool Ortak { get; }

    protected Veritabani(DbContextOptions<OtoKarsiBaglami> secenekler)
    {
        _secenekler = secenekler;
        Araclar = new AracKayitlari(Ac);
        Hesaplar = new HesapKayitlari(Ac);
        Ilanlar = new IlanKayitlari(Ac);
        Talepler = new TalepKayitlari(Ac);
        Favoriler = new FavoriKayitlari(Ac);
        Mesajlar = new MesajKayitlari(Ac);
        Ayarlar = new AyarKayitlari(Ac);
    }

    protected OtoKarsiBaglami Ac() => new(_secenekler);

    /// <summary>Sonraki sürümlerde eklenen tabloları kurulmuş veritabanına ekler. Var olan tablolara dokunmaz.</summary>
    /// <param name="tabloSorgusu">Var olan tabloların adlarını döndüren SQL.</param>
    protected static void EksikTablolariEkle(OtoKarsiBaglami db, string tabloSorgusu)
    {
        var olan = db.Database.SqlQueryRaw<string>(tabloSorgusu).ToHashSet();
        var model = db.GetService<IDesignTimeModel>().Model;
        var islemler = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel()).Where(i => i switch
        {
            CreateTableOperation t => !olan.Contains(t.Name),
            CreateIndexOperation x => !olan.Contains(x.Table),
            _ => false
        }).ToList();
        if (islemler.Count == 0) return;
        foreach (var komut in db.GetService<IMigrationsSqlGenerator>().Generate(islemler, model)) db.Database.ExecuteSqlRaw(komut.CommandText);
    }

    /// <summary>
    /// Sonraki sürümlerde eklenen sütunları var olan tablolara ekler. EnsureCreated ve CreateTables kurulmuş tabloyu değiştirmez.
    /// Yeni sütunlar boş bırakılabilir olmalıdır, eski satırlarda değerleri yoktur.
    /// </summary>
    /// <param name="sutunSorgusu">Tablo adı verilince o tablodaki sütun adlarını döndüren SQL. Tablo adının yeri {0}.</param>
    protected static void EksikSutunlariEkle(OtoKarsiBaglami db, string sutunSorgusu)
    {
        var sql = db.GetService<ISqlGenerationHelper>();
        foreach (var tablo in db.Model.GetRelationalModel().Tables)
        {
            var olan = db.Database.SqlQueryRaw<string>(sutunSorgusu, tablo.Name).ToHashSet();
            foreach (var sutun in tablo.Columns.Where(s => s.IsNullable && !olan.Contains(s.Name)))
            {
                var komut = "ALTER TABLE " + sql.DelimitIdentifier(tablo.Name, tablo.Schema) + " ADD COLUMN " + sql.DelimitIdentifier(sutun.Name) + " " + sutun.StoreType + " NULL";
                db.Database.ExecuteSqlRaw(komut);
            }
        }
    }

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
        EksikTablolariEkle(db, "SELECT name AS Value FROM sqlite_master WHERE type = 'table'");
        EksikSutunlariEkle(db, "SELECT name AS Value FROM pragma_table_info({0})");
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
        else
        {
            EksikTablolariEkle(db, $"SELECT table_name::text AS \"Value\" FROM information_schema.tables WHERE table_schema = '{Sema}'");
            EksikSutunlariEkle(db, $"SELECT column_name::text AS \"Value\" FROM information_schema.columns WHERE table_schema = '{Sema}' AND table_name = {{0}}");
        }
        HazirListeyiYukle(db);
        islem.Commit();
    }
}
