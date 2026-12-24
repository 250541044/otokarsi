using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace OtoKarsi.Veri;

/// <summary>SQLite veritabanı: araçlar, kullanıcılar ve ayarlar. Tek dosyadır, ayrı sunucu istemez.</summary>
public class Veritabani
{
    private const int HashTekrari = 210_000;
    private readonly string _baglanti;

    public Veritabani(string dosyaYolu)
    {
        _baglanti = new SqliteConnectionStringBuilder { DataSource = dosyaYolu }.ToString();
        TablolariOlustur();
    }

    // ---------- Araçlar ----------

    public List<Arac> AraclariGetir()
    {
        using var bag = Ac();
        using var komut = Komut(bag, """
            SELECT id, marka, model, ulke, kasa, yakitlar, fiyat, beygir, sifir_yuz, menzil, uretim_yeri, resim, logo, kunye
            FROM araclar ORDER BY id
            """);
        using var o = komut.ExecuteReader();
        var liste = new List<Arac>();
        while (o.Read())
        {
            liste.Add(new Arac
            {
                Id = o.GetInt32(0), Marka = o.GetString(1), Model = o.GetString(2), Ulke = o.GetString(3), Kasa = o.GetString(4),
                Yakitlar = o.GetString(5).Split('|', StringSplitOptions.RemoveEmptyEntries).ToList(),
                Fiyat = o.GetInt64(6), Beygir = o.GetInt32(7), SifirYuz = o.GetDouble(8), Menzil = o.GetInt32(9),
                UretimYeri = o.GetString(10), Resim = o.GetString(11), Logo = o.GetString(12), FotografKunyesi = o.GetString(13)
            });
        }
        return liste;
    }

    /// <summary>Id 0 ise yeni araç ekler, değilse var olanı günceller.</summary>
    public void AracKaydet(Arac a)
    {
        using var bag = Ac();
        if (a.Id == 0) AracEkle(bag, null, a);
        else
        {
            using var komut = Komut(bag, """
                UPDATE araclar SET marka=$marka, model=$model, ulke=$ulke, kasa=$kasa, yakitlar=$yakitlar, fiyat=$fiyat, beygir=$beygir,
                    sifir_yuz=$sifir, menzil=$menzil, uretim_yeri=$yer, resim=$resim, logo=$logo, kunye=$kunye
                WHERE id=$id
                """);
            AracParametreleri(komut, a);
            komut.Parameters.AddWithValue("$id", a.Id);
            komut.ExecuteNonQuery();
        }
    }

    public void AracSil(int id)
    {
        using var bag = Ac();
        using var komut = Komut(bag, "DELETE FROM araclar WHERE id=$id", ("$id", id));
        komut.ExecuteNonQuery();
    }

    // ---------- Kullanıcılar ----------

    public bool KullaniciVarMi()
    {
        using var bag = Ac();
        using var komut = Komut(bag, "SELECT COUNT(*) FROM kullanicilar");
        return (long)komut.ExecuteScalar()! > 0;
    }

    /// <summary>Şifrenin kendisi saklanmaz, yalnızca tuzlanmış özeti (PBKDF2) saklanır.</summary>
    public void KullaniciEkle(string ad, string sifre)
    {
        var tuz = RandomNumberGenerator.GetBytes(16);
        using var bag = Ac();
        using var komut = Komut(bag, "INSERT INTO kullanicilar (ad, tuz, ozet) VALUES ($ad, $tuz, $ozet)",
            ("$ad", ad.Trim()), ("$tuz", tuz), ("$ozet", Ozet(sifre, tuz)));
        komut.ExecuteNonQuery();
    }

    public bool GirisDogruMu(string ad, string sifre)
    {
        using var bag = Ac();
        using var komut = Komut(bag, "SELECT tuz, ozet FROM kullanicilar WHERE ad=$ad", ("$ad", ad.Trim()));
        using var o = komut.ExecuteReader();
        if (!o.Read()) return false;
        return CryptographicOperations.FixedTimeEquals(Ozet(sifre, (byte[])o[0]), (byte[])o[1]);
    }

    private static byte[] Ozet(string sifre, byte[] tuz) =>
        Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, HashTekrari, HashAlgorithmName.SHA256, 32);

    // ---------- Ayarlar ----------

    public string? AyarOku(string anahtar)
    {
        using var bag = Ac();
        using var komut = Komut(bag, "SELECT deger FROM ayarlar WHERE anahtar=$a", ("$a", anahtar));
        return komut.ExecuteScalar() as string;
    }

    public void AyarYaz(string anahtar, string deger)
    {
        using var bag = Ac();
        using var komut = Komut(bag, "INSERT INTO ayarlar VALUES ($a, $d) ON CONFLICT(anahtar) DO UPDATE SET deger=$d", ("$a", anahtar), ("$d", deger));
        komut.ExecuteNonQuery();
    }

    // ---------- Kurulum ----------

    private void TablolariOlustur()
    {
        using var bag = Ac();
        using var islem = bag.BeginTransaction();

        using (var varMi = Komut(bag, "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='araclar'"))
        {
            varMi.Transaction = islem;
            if ((long)varMi.ExecuteScalar()! > 0) return;
        }

        using (var komut = Komut(bag, """
            CREATE TABLE araclar (
                id INTEGER PRIMARY KEY AUTOINCREMENT, marka TEXT NOT NULL, model TEXT NOT NULL, ulke TEXT NOT NULL, kasa TEXT NOT NULL,
                yakitlar TEXT NOT NULL, fiyat INTEGER NOT NULL, beygir INTEGER NOT NULL, sifir_yuz REAL NOT NULL, menzil INTEGER NOT NULL,
                uretim_yeri TEXT NOT NULL, resim TEXT NOT NULL, logo TEXT NOT NULL, kunye TEXT NOT NULL);
            CREATE TABLE kullanicilar (id INTEGER PRIMARY KEY AUTOINCREMENT, ad TEXT NOT NULL UNIQUE COLLATE NOCASE, tuz BLOB NOT NULL, ozet BLOB NOT NULL);
            CREATE TABLE ayarlar (anahtar TEXT PRIMARY KEY, deger TEXT NOT NULL);
            """))
        {
            komut.Transaction = islem;
            komut.ExecuteNonQuery();
        }

        // İlk açılış: hazır araç listesini içeri al
        foreach (var a in AracDeposu.HazirListeyiOku()) AracEkle(bag, islem, a);
        islem.Commit();
    }

    private static void AracEkle(SqliteConnection bag, SqliteTransaction? islem, Arac a)
    {
        using var komut = Komut(bag, """
            INSERT INTO araclar (marka, model, ulke, kasa, yakitlar, fiyat, beygir, sifir_yuz, menzil, uretim_yeri, resim, logo, kunye)
            VALUES ($marka, $model, $ulke, $kasa, $yakitlar, $fiyat, $beygir, $sifir, $menzil, $yer, $resim, $logo, $kunye)
            RETURNING id
            """);
        komut.Transaction = islem;
        AracParametreleri(komut, a);
        a.Id = Convert.ToInt32(komut.ExecuteScalar());
    }

    private static void AracParametreleri(SqliteCommand komut, Arac a)
    {
        var p = komut.Parameters;
        p.AddWithValue("$marka", a.Marka); p.AddWithValue("$model", a.Model); p.AddWithValue("$ulke", a.Ulke); p.AddWithValue("$kasa", a.Kasa);
        p.AddWithValue("$yakitlar", string.Join('|', a.Yakitlar)); p.AddWithValue("$fiyat", (long)a.Fiyat); p.AddWithValue("$beygir", a.Beygir);
        p.AddWithValue("$sifir", a.SifirYuz); p.AddWithValue("$menzil", a.Menzil); p.AddWithValue("$yer", a.UretimYeri);
        p.AddWithValue("$resim", a.Resim); p.AddWithValue("$logo", a.Logo); p.AddWithValue("$kunye", a.FotografKunyesi);
    }

    private SqliteConnection Ac()
    {
        var bag = new SqliteConnection(_baglanti);
        bag.Open();
        return bag;
    }

    private static SqliteCommand Komut(SqliteConnection bag, string sql, params (string Ad, object Deger)[] parametreler)
    {
        var komut = bag.CreateCommand();
        komut.CommandText = sql;
        foreach (var (ad, deger) in parametreler) komut.Parameters.AddWithValue(ad, deger);
        return komut;
    }
}
