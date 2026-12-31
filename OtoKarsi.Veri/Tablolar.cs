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
    public DbSet<Ilan> Ilanlar => Set<Ilan>();
    public DbSet<IlanFotografi> IlanFotograflari => Set<IlanFotografi>();
    public DbSet<Talep> Talepler => Set<Talep>();
    public DbSet<Degerlendirme> Degerlendirmeler => Set<Degerlendirme>();
    public DbSet<Favori> Favoriler => Set<Favori>();
    public DbSet<Mesaj> Mesajlar => Set<Mesaj>();
    public DbSet<AyarKaydi> Ayarlar => Set<AyarKaydi>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        if (Database.IsNpgsql()) model.HasDefaultSchema(OrtakVeritabani.Sema); // SQLite'ta şema yoktur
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
            h.ToTable("hesaplar", t =>
            {
                t.HasCheckConstraint("CK_hesaplar_Telefon", TelefonKurali.Sql(nameof(KurumHesabi.Telefon)));
                t.HasCheckConstraint("CK_hesaplar_CepTelefonu", TelefonKurali.Sql(nameof(KullaniciHesabi.CepTelefonu)));
            });
            h.HasIndex(x => x.Anahtar).IsUnique();
            h.Property(x => x.Tuz);
            h.Property(x => x.Ozet);
            h.HasDiscriminator<string>("tur")
                .HasValue<KullaniciHesabi>("kullanici").HasValue<KurumHesabi>("kurum").HasValue<YoneticiHesabi>("yonetici");
        });
        model.Entity<KurumHesabi>(k =>
        {
            k.Ignore(x => x.Konum);
        });
        model.Entity<Ilan>(i =>
        {
            i.ToTable("ilanlar");
            i.Property(x => x.Fiyat).HasConversion<long>();
            i.Property(x => x.Depozito).HasConversion<long?>();
            i.Ignore(x => x.Donanimlar);
            i.Ignore(x => x.Kirada);
            i.Ignore(x => x.BosalacagiGun);
            i.Property(x => x.Tur);
            i.HasQueryFilter(x => x.Tur == Ilan.Kiralik);
            i.Property(x => x.Vites).HasConversion<string>();
            i.HasOne<AracKaydi>().WithMany().HasForeignKey(x => x.AracId).OnDelete(DeleteBehavior.Restrict);
            i.HasOne(x => x.Kurum).WithMany().HasForeignKey(x => x.KurumId).OnDelete(DeleteBehavior.Cascade);
            i.HasOne(x => x.Fotograf).WithOne().HasForeignKey<IlanFotografi>(f => f.IlanId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<IlanFotografi>(f =>
        {
            f.ToTable("ilan_fotograflari");
            f.HasKey(x => x.IlanId);
        });
        model.Entity<Talep>(t =>
        {
            t.ToTable("talepler", tablo => tablo.HasCheckConstraint("CK_talepler_Telefon", TelefonKurali.Sql(nameof(Talep.Telefon))));
            t.Property(x => x.Tutar).HasConversion<long>();
            t.Property(x => x.Tur);
            t.HasQueryFilter(x => x.Tur == Ilan.Kiralik);
            t.Property(x => x.Durum).HasConversion<string>();
            t.HasOne<Ilan>().WithMany().HasForeignKey(x => x.IlanId).OnDelete(DeleteBehavior.SetNull);
            t.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
            t.HasOne(x => x.Kurum).WithMany().HasForeignKey(x => x.KurumId).OnDelete(DeleteBehavior.Cascade);
            t.HasOne(x => x.Degerlendirme).WithOne().HasForeignKey<Degerlendirme>(d => d.TalepId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<Degerlendirme>(d =>
        {
            d.ToTable("degerlendirmeler");
            d.HasKey(x => x.TalepId);
            d.HasOne<KurumHesabi>().WithMany().HasForeignKey(x => x.KurumId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<Favori>(f =>
        {
            f.ToTable("favoriler");
            f.HasKey(x => new { x.KullaniciId, x.IlanId });
            f.HasQueryFilter(x => x.Ilan!.Tur == Ilan.Kiralik);
            f.HasOne<KullaniciHesabi>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
            f.HasOne(x => x.Ilan).WithMany().HasForeignKey(x => x.IlanId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<Mesaj>(m =>
        {
            m.ToTable("mesajlar");
            m.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
            m.HasOne(x => x.Kurum).WithMany().HasForeignKey(x => x.KurumId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<AyarKaydi>(a =>
        {
            a.ToTable("ayarlar");
            a.HasKey(x => x.Anahtar);
        });
    }
}
