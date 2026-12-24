using Microsoft.EntityFrameworkCore;

namespace OtoKarsi.Veri;

// Veritabanı satırları. Ekranlar bunları değil, Arac sınıfını kullanır.

public class MarkaKaydi
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Ulke { get; set; } = "";
    public string Logo { get; set; } = "";
    public List<AracKaydi> Araclar { get; set; } = [];
}

public class YakitKaydi
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public List<AracKaydi> Araclar { get; set; } = [];
}

public class AracKaydi
{
    public int Id { get; set; }
    public int MarkaId { get; set; }
    public MarkaKaydi Marka { get; set; } = null!;
    public string Model { get; set; } = "";
    public string Kasa { get; set; } = "";
    public List<YakitKaydi> Yakitlar { get; set; } = [];
    public decimal Fiyat { get; set; }
    public int Beygir { get; set; }
    public double SifirYuz { get; set; }
    public int Menzil { get; set; }
    public string UretimYeri { get; set; } = "";
    public string Resim { get; set; } = "";
    public string FotografKunyesi { get; set; } = "";
}

public class AyarKaydi
{
    public string Anahtar { get; set; } = "";
    public string Deger { get; set; } = "";
}

/// <summary>Tabloları ve aralarındaki ilişkileri tanımlar (Entity Framework Core).</summary>
public class OtoKarsiBaglami(DbContextOptions<OtoKarsiBaglami> secenekler) : DbContext(secenekler)
{
    public DbSet<MarkaKaydi> Markalar => Set<MarkaKaydi>();
    public DbSet<YakitKaydi> Yakitlar => Set<YakitKaydi>();
    public DbSet<AracKaydi> Araclar => Set<AracKaydi>();
    public DbSet<Hesap> Hesaplar => Set<Hesap>();
    public DbSet<AyarKaydi> Ayarlar => Set<AyarKaydi>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<MarkaKaydi>(m =>
        {
            m.ToTable("markalar");
            m.HasIndex(x => x.Ad).IsUnique();
        });
        model.Entity<YakitKaydi>(y =>
        {
            y.ToTable("yakitlar");
            y.HasIndex(x => x.Ad).IsUnique();
        });
        model.Entity<AracKaydi>(a =>
        {
            a.ToTable("araclar");
            a.Property(x => x.Fiyat).HasConversion<long>(); // tam lira
            a.HasOne(x => x.Marka).WithMany(m => m.Araclar).HasForeignKey(x => x.MarkaId).OnDelete(DeleteBehavior.Restrict);
            a.HasMany(x => x.Yakitlar).WithMany(y => y.Araclar).UsingEntity("arac_yakitlari");
        });
        // Üç hesap türü tek tabloda durur, "tur" sütunu hangisi olduğunu söyler
        model.Entity<Hesap>(h =>
        {
            h.ToTable("hesaplar");
            h.HasIndex(x => x.Anahtar).IsUnique();
            h.Property(x => x.Tuz);
            h.Property(x => x.Ozet);
            h.HasDiscriminator<string>("tur")
                .HasValue<KullaniciHesabi>("kullanici").HasValue<KurumHesabi>("kurum").HasValue<YoneticiHesabi>("yonetici");
        });
        model.Entity<AyarKaydi>(a =>
        {
            a.ToTable("ayarlar");
            a.HasKey(x => x.Anahtar);
        });
    }
}
