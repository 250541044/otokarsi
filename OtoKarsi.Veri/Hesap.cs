using System.Security.Cryptography;

namespace OtoKarsi.Veri;

public enum HesapTuru { Kullanici, Kurum, Yonetici }

public static class HesapTurleri
{
    /// <summary>Ekranda görünen adı.</summary>
    public static string Ad(this HesapTuru tur) => tur switch
    {
        HesapTuru.Kurum => "Kurum", HesapTuru.Yonetici => "Yönetici", _ => "Kullanıcı"
    };
}

/// <summary>Telefon 11 hanedir. Aynı kural kaydetmeden önce programda, kayıt sırasında da veritabanında denetlenir.</summary>
public static class TelefonKurali
{
    public const int Hane = 11;
    public const string Uyari = "Telefonu 11 hane olarak yaz.";

    public static bool Gecerli(string telefon) => telefon.Count(char.IsAsciiDigit) == Hane;

    /// <summary>Kuralın CHECK hali: yazının uzunluğundan rakamsız uzunluğu çıkınca hane sayısı kalır. Boş (NULL) değer kurala takılmaz.</summary>
    internal static string Sql(string sutun)
    {
        var rakamsiz = $"\"{sutun}\"";
        for (var rakam = 0; rakam <= 9; rakam++) rakamsiz = $"replace({rakamsiz}, '{rakam}', '')";
        return $"length(\"{sutun}\") - length({rakamsiz}) = {Hane}";
    }
}

/// <summary>Programa giriş yapan herkesin ortak özellikleri. Neye izni olduğunu her hesap türü kendisi söyler.</summary>
public abstract class Hesap
{
    public const int EnKisaSifre = 6;
    private const int HashTekrari = 210_000;

    public int Id { get; private set; }
    public string KullaniciAdi { get; private set; } = "";

    /// <summary>Kullanıcı adının sade hali: "Ayşe" ile "ayse" aynı hesap sayılır.</summary>
    public string Anahtar { get; private set; } = "";

    public DateTime KayitTarihi { get; private set; } = DateTime.UtcNow;

    // Şifrenin kendisi saklanmaz, yalnızca tuzlanmış özeti (PBKDF2) saklanır
    internal byte[] Tuz { get; private set; } = [];
    internal byte[] Ozet { get; private set; } = [];

    public abstract HesapTuru Tur { get; }

    /// <summary>Menüde ve ilanlarda görünen ad.</summary>
    public abstract string GorunenAd { get; }

    public virtual bool IlanVerebilir => false;
    public virtual bool AraclariYonetebilir => false;

    public static string AnahtarYap(string kullaniciAdi) => AracDeposu.Sadelestir(kullaniciAdi.Trim());

    public void GirisBilgisiVer(string kullaniciAdi, string sifre)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi)) throw new HesapHatasi("Kullanıcı adını yaz.");
        SifreYenile(sifre);
        KullaniciAdi = kullaniciAdi.Trim();
        Anahtar = AnahtarYap(kullaniciAdi);
    }

    /// <summary>Eski şifre artık çalışmaz. Her seferinde yeni tuz üretilir.</summary>
    internal void SifreYenile(string sifre)
    {
        if (sifre.Length < EnKisaSifre) throw new HesapHatasi($"Şifre en az {EnKisaSifre} karakter olmalı.");
        Tuz = RandomNumberGenerator.GetBytes(16);
        Ozet = OzetCikar(sifre, Tuz);
    }

    public bool SifreDogruMu(string sifre) => CryptographicOperations.FixedTimeEquals(OzetCikar(sifre, Tuz), Ozet);

    private static byte[] OzetCikar(string sifre, byte[] tuz) =>
        Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, HashTekrari, HashAlgorithmName.SHA256, 32);
}

/// <summary>Araç arayan kişi.</summary>
public class KullaniciHesabi : Hesap
{
    public string AdSoyad { get; set; } = "";
    /// <summary>Son talepte yazdığı numara, sonraki talepte hazır gelir.</summary>
    public string? CepTelefonu { get; set; }
    /// <summary>Google ile giren hesabın Google'daki değişmeyen numarası.</summary>
    public string? GoogleKimlik { get; internal set; }
    public override HesapTuru Tur => HesapTuru.Kullanici;
    public override string GorunenAd => AdSoyad;
}

/// <summary>Araçlarını kiraya veren rent a car. İlan verebilmesi için yöneticinin onaylaması gerekir.</summary>
public class KurumHesabi : Hesap
{
    public string Unvan { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Sehir { get; set; } = "";
    public bool Onayli { get; set; }
    // Kurum panelinden doldurulan tanıtım bilgileri. Yazılmamışsa boştur.
    public string? Adres { get; set; }
    public string? CalismaSaatleri { get; set; }
    public string? Hakkinda { get; set; }
    // Kurumun haritada işaretlediği yer. İşaretlenmemişse boştur.
    public double? Enlem { get; internal set; }
    public double? Boylam { get; internal set; }
    public Konum? Konum => Enlem is { } e && Boylam is { } b ? new Konum(e, b) : null;
    public override HesapTuru Tur => HesapTuru.Kurum;
    public override string GorunenAd => Unvan;
    public override bool IlanVerebilir => Onayli;
}

/// <summary>Araç listesini ve kurum başvurularını yönetir.</summary>
public class YoneticiHesabi : Hesap
{
    public override HesapTuru Tur => HesapTuru.Yonetici;
    public override string GorunenAd => KullaniciAdi;
    public override bool AraclariYonetebilir => true;
}

/// <summary>Kullanıcıya olduğu gibi gösterilebilecek hata.</summary>
public class KayitHatasi(string mesaj) : Exception(mesaj);

public class HesapHatasi(string mesaj) : KayitHatasi(mesaj);
