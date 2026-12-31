namespace OtoKarsi.Veri;

/// <summary>Ekranların ortak kullandığı bilgiler: araçlar, karşılaştırma listesi, giriş yapan hesap.</summary>
public static class Uygulama
{
    public const int EnFazlaKarsilastirma = 3;
    /// <summary>Harita sunucuları isteği yapan programın kendini tanıtmasını ister. Kişisel bilgi yazılmaz.</summary>
    public const string InternetAdi = "student-desktop-app/1.0 (generic client)";
    private static readonly List<int> _karsilastirma = [];

    /// <summary>Araçların, hesapların ve ilanların okunduğu veritabanı: ortak ya da yerel.</summary>
    public static Veritabani Db { get; private set; } = null!;
    /// <summary>Bu bilgisayarın dosyası. Tema gibi kişisel ayarlar her zaman buradadır.</summary>
    public static YerelVeritabani Yerel { get; private set; } = null!;
    public static AracDeposu Araclar { get; private set; } = null!;
    public static Hesap? Hesap { get; private set; }
    /// <summary>Modellerin yayındaki ilan sayıları ve en düşük günlük kiraları, katalogda gösterilir.</summary>
    public static IReadOnlyDictionary<int, ModelIlanlari> ModelIlanlari { get; set; } = new Dictionary<int, ModelIlanlari>();
    public static IAracOnerici Onerici { get; set; } = new GeminiOnerici(() => null);
    public static GoogleGirisi Google { get; set; } = new(() => null, _ => { });
    public static IKiralamaYerleri KiralamaYerleri { get; set; } = new OsmYerleri(() => Yerel.Ayarlar);
    public static IKiralamaYerleri SarjYerleri { get; set; } = new OsmYerleri(() => Yerel.Ayarlar, YerTuru.Sarj);
    public static IHavaDurumu HavaDurumu { get; set; } = new OpenMeteo();

    public static event Action? AraclarDegisti;
    public static event Action? KarsilastirmaDegisti;
    public static event Action? HesapDegisti;
    public static event Action? VeritabaniDegisti;

    public static IReadOnlyList<int> Karsilastirma => _karsilastirma;

    public static void Baslat(string veritabaniYolu)
    {
        Db = Yerel = new YerelVeritabani(veritabaniYolu);
        Araclar = new AracDeposu(Db.Araclar.Hepsi());
    }

    /// <summary>Kayıtların okunduğu yeri değiştirir. Numaralar öbür veritabanında başka kayıtları gösterdiği için hesap ve karşılaştırma sıfırlanır.</summary>
    public static void VeritabaniniDegistir(Veritabani yeni) => VeritabaniniDegistir(yeni, new AracDeposu(yeni.Araclar.Hepsi()));

    /// <param name="araclar">Önceden okunur; okunamazsa hiçbir şey değişmemiş olur.</param>
    public static void VeritabaniniDegistir(Veritabani yeni, AracDeposu araclar)
    {
        HesapAyarla(null);
        KarsilastirmaAyarla([]);
        Db = yeni;
        Araclar = araclar;
        ModelIlanlari = new Dictionary<int, ModelIlanlari>();
        AraclarDegisti?.Invoke();
        VeritabaniDegisti?.Invoke();
    }

    public static void AraclariYenile()
    {
        Araclar = new AracDeposu(Db.Araclar.Hepsi());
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

    /// <summary>Hesabın son durumunu veritabanından okur: kurum bu sırada onaylanmış olabilir.</summary>
    public static void HesabiTazele()
    {
        if (Hesap is not null) Hesap = Db.Hesaplar.Getir(Hesap.Id);
    }

    /// <summary>Arka planda yeniden okunan hesabı koyar. Bu sırada çıkış yapıldıysa ya da hesap değiştiyse dokunmaz.</summary>
    public static void HesabiTazele(Hesap? okunan)
    {
        if (okunan is not null && Hesap?.Id == okunan.Id) Hesap = okunan;
    }

    /// <summary>Giriş yapan hesabı değiştirir. null verilirse çıkış yapılır.</summary>
    public static void HesapAyarla(Hesap? hesap)
    {
        Hesap = hesap;
        HesapDegisti?.Invoke();
    }
}
