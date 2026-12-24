namespace OtoKarsi.Veri;

/// <summary>Ekranların ortak kullandığı bilgiler: araçlar, karşılaştırma listesi, giriş yapan kullanıcı.</summary>
public static class Uygulama
{
    public const int EnFazlaKarsilastirma = 3;
    private static readonly List<int> _karsilastirma = [];

    public static Veritabani Db { get; private set; } = null!;
    public static AracDeposu Araclar { get; private set; } = null!;
    public static string? Kullanici { get; private set; }

    public static event Action? AraclarDegisti;
    public static event Action? KarsilastirmaDegisti;
    public static event Action? KullaniciDegisti;

    public static IReadOnlyList<int> Karsilastirma => _karsilastirma;

    public static void Baslat(string veritabaniYolu)
    {
        Db = new Veritabani(veritabaniYolu);
        Araclar = new AracDeposu(Db.AraclariGetir());
    }

    public static void AraclariYenile()
    {
        Araclar = new AracDeposu(Db.AraclariGetir());
        AraclarDegisti?.Invoke();
        if (_karsilastirma.RemoveAll(id => Araclar.Hepsi.All(a => a.Id != id)) > 0) KarsilastirmaDegisti?.Invoke();
    }

    /// <summary>Araç listede yoksa ekler, varsa çıkarır. Liste doluysa false döner.</summary>
    public static bool KarsilastirmaDegistir(int aracId)
    {
        if (!_karsilastirma.Remove(aracId))
        {
            if (_karsilastirma.Count >= EnFazlaKarsilastirma) return false;
            _karsilastirma.Add(aracId);
        }
        KarsilastirmaDegisti?.Invoke();
        return true;
    }

    public static void KarsilastirmaAyarla(IEnumerable<int> aracIdleri)
    {
        var yeni = aracIdleri.Distinct().Take(EnFazlaKarsilastirma).ToList();
        if (yeni.SequenceEqual(_karsilastirma)) return;
        _karsilastirma.Clear();
        _karsilastirma.AddRange(yeni);
        KarsilastirmaDegisti?.Invoke();
    }

    public static void KullaniciAyarla(string? ad)
    {
        Kullanici = ad;
        KullaniciDegisti?.Invoke();
    }
}
