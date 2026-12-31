using System.Text.RegularExpressions;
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

    /// <summary>Modelde tanımlı CHECK kuralları. Kurulmuş tabloya her veritabanı kendi yoluyla ekler.</summary>
    protected static IEnumerable<ICheckConstraint> Kurallar(OtoKarsiBaglami db) =>
        db.GetService<IDesignTimeModel>().Model.GetRelationalModel().Tables.SelectMany(t => t.CheckConstraints);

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
public partial class YerelVeritabani : Veritabani
{
    public override bool Ortak => false;

    public YerelVeritabani(string dosyaYolu) : base(Secenekler(dosyaYolu))
    {
        using var db = Ac();
        db.Database.EnsureCreated();
        EksikTablolariEkle(db, "SELECT name AS Value FROM sqlite_master WHERE type = 'table'");
        EksikSutunlariEkle(db, "SELECT name AS Value FROM pragma_table_info({0})");
        EksikKurallariEkle(db);
        HazirListeyiYukle(db);
    }

    // SQLite var olan tabloya CHECK ekleyemez, aynı işi yazmadan önce çalışan tetikleyici yapar
    private static void EksikKurallariEkle(OtoKarsiBaglami db)
    {
        var tablolar = db.Database.SqlQueryRaw<string>("SELECT sql AS Value FROM sqlite_master WHERE type = 'table'").ToList();
        foreach (var kural in Kurallar(db).Where(k => !tablolar.Any(t => t.Contains(k.Name!))))
        {
            var tablo = kural.EntityType.GetTableName();
            var sutunlar = string.Join(", ", Sutunlar().Matches(kural.Sql).Select(m => m.Value).Distinct());
            foreach (var (ek, olay) in new[] { ("ekle", "INSERT"), ("degistir", "UPDATE OF " + sutunlar) })
            {
                var komut = $"CREATE TRIGGER IF NOT EXISTS \"{kural.Name}_{ek}\" BEFORE {olay} ON \"{tablo}\" WHEN NOT ({Sutunlar().Replace(kural.Sql, "NEW.$0")}) "
                    + $"BEGIN SELECT RAISE(ABORT, 'CHECK constraint failed: {kural.Name}'); END";
                db.Database.ExecuteSqlRaw(komut);
            }
        }
    }

    [GeneratedRegex("\"\\w+\"")]
    private static partial Regex Sutunlar();

    private static DbContextOptions<OtoKarsiBaglami> Secenekler(string dosyaYolu)
    {
        var baglanti = new SqliteConnectionStringBuilder { DataSource = dosyaYolu }.ToString();
        return new DbContextOptionsBuilder<OtoKarsiBaglami>().UseSqlite(baglanti).Options;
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
            EksikKurallariEkle(db);
        }
        HazirListeyiYukle(db);
        islem.Commit();
    }

    // NOT VALID: eski satırlar taranmaz, kural bundan sonra yazılan satırlarda çalışır
    private static void EksikKurallariEkle(OtoKarsiBaglami db)
    {
        var olan = db.Database.SqlQueryRaw<string>($"SELECT conname::text AS \"Value\" FROM pg_constraint WHERE contype = 'c' AND connamespace = '{Sema}'::regnamespace").ToHashSet();
        foreach (var komut in Kurallar(db).Where(k => !olan.Contains(k.Name!)).Select(KuralKomutu)) db.Database.ExecuteSqlRaw(komut);
    }

    internal static string KuralKomutu(ICheckConstraint kural) =>
        $"ALTER TABLE \"{Sema}\".\"{kural.EntityType.GetTableName()}\" ADD CONSTRAINT \"{kural.Name}\" CHECK ({kural.Sql}) NOT VALID";
}
