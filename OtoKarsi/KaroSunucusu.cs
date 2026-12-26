using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace OtoKarsi;

/// <summary>
/// Harita bileşeni ile OpenStreetMap arasındaki aracı. Bileşen her harita parçası için sunucuya yeniden bağlanır, bu da haritayı yavaşlatır.
/// Aracı yalnızca bu bilgisayardan erişilen bir adreste bekler ve bütün parçaları açık kalan tek bağlantıdan alır.
/// Bileşen ekranın çevresindekileri de ister; onları ilk seferde geri çevirerek ekranda görünenleri öne geçirir.
/// </summary>
public sealed class KaroSunucusu
{
    /// <summary>OpenStreetMap kuralı: harita isteyen program kendi adını söylemelidir. Adı olmayan programlar engellenir.</summary>
    public const string ProgramAdi = "otokarsi/1.0";
    private const string Kaynak = "https://tile.openstreetmap.org/";
    private const int EnYakin = 19;

    private static readonly Lazy<KaroSunucusu?> Tek = new(Baslat);
    private static readonly HttpClient Istemci = IstemciYap();
    private static readonly ConcurrentDictionary<string, byte> Ertelenen = new();
    private static Gorunum? _gorunum;
    private readonly HttpListener _dinleyici;
    private readonly string _adres;

    private KaroSunucusu(HttpListener dinleyici, string adres) => (_dinleyici, _adres) = (dinleyici, adres);

    /// <summary>Haritanın parça adresi kalıbı: {1} yakınlık, {2} ve {3} parçanın yeri. Aracı açılamazsa harita doğrudan OpenStreetMap'e bağlanır.</summary>
    public static string AdresKalibi => (Tek.Value?._adres ?? Kaynak) + "{1}/{2}/{3}.png";

    /// <summary>Haritanın ekranda görünen bölümü. Değerler bütün dünyanın kesridir: (0,0) sol üst, (1,1) sağ alt köşe.</summary>
    internal record Gorunum(double Sol, double Ust, double Sag, double Alt)
    {
        public bool Icinde(int z, int x, int y)
        {
            double n = 1 << z;
            return (x + 1) / n > Sol && x / n < Sag && (y + 1) / n > Ust && y / n < Alt;
        }
    }

    /// <summary>Harita kaydıkça çağrılır: önce bu bölümün parçaları verilir.</summary>
    public static void Gorunen(Konum solUst, Konum sagAlt)
    {
        var (sol, ust) = Kesir(solUst);
        var (sag, alt) = Kesir(sagAlt);
        _gorunum = new Gorunum(sol, ust, sag, alt);
    }

    internal static (double X, double Y) Kesir(Konum k) =>
        ((k.Boylam + 180) / 360, (1 - Math.Asinh(Math.Tan(k.Enlem * Math.PI / 180)) / Math.PI) / 2);

    /// <summary>Ekran dışındaki parça ilk istendiğinde ertelenir. Bileşen onu görünenlerden sonra yeniden ister, o zaman verilir.</summary>
    private static bool Ertele(string yol, int z, int x, int y)
    {
        if (_gorunum is not { } g || g.Icinde(z, x, y)) return false;
        if (Ertelenen.TryRemove(yol, out _)) return false;
        if (Ertelenen.Count > 5000) Ertelenen.Clear();
        return Ertelenen.TryAdd(yol, 0);
    }

    private static KaroSunucusu? Baslat()
    {
        for (var deneme = 0; deneme < 3; deneme++)
        {
            var adres = $"http://localhost:{BosKapi()}/";
            var dinleyici = new HttpListener { Prefixes = { adres } };
            try { dinleyici.Start(); }
            catch (HttpListenerException) { continue; } // kapıyı bu arada başka program almış olabilir
            // Bileşen beklerken havuzdaki iş parçacıklarını tutar; aracıya da yer kalsın diye havuz baştan geniş açılır
            ThreadPool.GetMinThreads(out var isci, out var giris);
            ThreadPool.SetMinThreads(Math.Max(isci, 64), giris);
            var sunucu = new KaroSunucusu(dinleyici, adres);
            _ = Task.Run(sunucu.Dinle);
            return sunucu;
        }
        return null;
    }

    private static int BosKapi()
    {
        using var deneme = new TcpListener(IPAddress.Loopback, 0);
        deneme.Start();
        return ((IPEndPoint)deneme.LocalEndpoint).Port;
    }

    private async Task Dinle()
    {
        while (_dinleyici.IsListening)
            _ = Cevapla(await _dinleyici.GetContextAsync().ConfigureAwait(false));
    }

    private static async Task Cevapla(HttpListenerContext istek)
    {
        try
        {
            if (Karo(istek.Request.Url!.AbsolutePath) is not var (z, x, y)) istek.Response.StatusCode = 404;
            else if ($"{z}/{x}/{y}.png" is var yol && Ertele(yol, z, x, y)) istek.Response.StatusCode = 503;
            else
            {
                using var cevap = await Istemci.GetAsync(Kaynak + yol).ConfigureAwait(false);
                istek.Response.StatusCode = (int)cevap.StatusCode;
                if (cevap.IsSuccessStatusCode)
                {
                    var resim = await cevap.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                    istek.Response.ContentType = "image/png";
                    istek.Response.ContentLength64 = resim.Length;
                    await istek.Response.OutputStream.WriteAsync(resim).ConfigureAwait(false);
                }
            }
            istek.Response.Close();
        }
        catch (Exception hata) when (hata is HttpRequestException or TaskCanceledException or HttpListenerException or InvalidOperationException or IOException)
        {
            istek.Response.Abort(); // internet yok ya da harita bu parçadan vazgeçti
        }
    }

    /// <summary>"/6/38/24.png" → (6, 38, 24). Harita parçası olmayan istekler dışarı gönderilmez.</summary>
    internal static (int Z, int X, int Y)? Karo(string yol)
    {
        var p = yol.Trim('/').Split('/');
        if (p.Length != 3 || !p[2].EndsWith(".png") || !int.TryParse(p[0], out var z) || !int.TryParse(p[1], out var x) || !int.TryParse(p[2][..^4], out var y)) return null;
        return z is >= 0 and <= EnYakin && x >= 0 && y >= 0 && x < 1 << z && y < 1 << z ? (z, x, y) : null;
    }

    private static HttpClient IstemciYap()
    {
        var istemci = new HttpClient(new SocketsHttpHandler { PooledConnectionIdleTimeout = TimeSpan.FromMinutes(5), AutomaticDecompression = DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromSeconds(20),
            DefaultRequestVersion = HttpVersion.Version20, // tek bağlantıda birçok parça aynı anda gelir
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower
        };
        istemci.DefaultRequestHeaders.UserAgent.ParseAdd(ProgramAdi);
        return istemci;
    }
}
