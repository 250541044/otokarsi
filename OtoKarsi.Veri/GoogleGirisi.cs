using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OtoKarsi.Veri;

/// <summary>Google'dan alınan en az bilgi: değişmeyen hesap numarası ve ad. E-posta istenmez.</summary>
public record GoogleKisi(string Kimlik, string Ad);

/// <summary>Google Cloud'da açılan "Desktop app" istemcisinin bilgileri.</summary>
public record GoogleIstemci(string Id, string Gizli)
{
    public const string IdSonu = ".apps.googleusercontent.com";
}

/// <summary>
/// Google ile giriş (OAuth 2.0, PKCE). Şifre programa hiç gelmez: kişi kendi tarayıcısında Google'a girer,
/// Google da sonucu bu bilgisayarda açılan geçici adrese (127.0.0.1) gönderir.
/// </summary>
/// <param name="istemci">Kayıtlı istemci bilgisi, yoksa null.</param>
/// <param name="tarayiciAc">Verilen adresi kişinin tarayıcısında açar.</param>
public class GoogleGirisi(Func<GoogleIstemci?> istemci, Action<string> tarayiciAc, HttpMessageHandler? baglanti = null)
{
    private const string GirisAdresi = "https://accounts.google.com/o/oauth2/v2/auth", JetonAdresi = "https://oauth2.googleapis.com/token";
    private static readonly TimeSpan EnCokBekleme = TimeSpan.FromMinutes(3);

    private readonly HttpClient _http = new(baglanti ?? new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };

    public bool Hazir => istemci() is not null;

    /// <summary>Tarayıcıyı açar ve kişinin girmesini bekler. Vazgeçilirse ya da olmazsa HesapHatasi verir.</summary>
    public async Task<GoogleKisi> GirisYap(CancellationToken iptal)
    {
        var kayitli = istemci() ?? throw new HesapHatasi("Google girişi henüz ayarlanmamış. Yönetici, Yönetim sayfasındaki Google girişi bölümünden ayarlayabilir.");
        using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sure.CancelAfter(EnCokBekleme);
        using var dinleyici = Dinle(out var donus);
        string durum = Rastgele(), nonce = Rastgele(), sir = Rastgele();
        try
        {
            tarayiciAc(GirisAdresi + "?" + Sorgu(("client_id", kayitli.Id), ("redirect_uri", donus), ("response_type", "code"), ("scope", "openid profile"), ("state", durum),
                ("nonce", nonce), ("code_challenge", Kodla(SHA256.HashData(Encoding.ASCII.GetBytes(sir)))), ("code_challenge_method", "S256"), ("prompt", "select_account")));
            var kod = await KoduBekle(dinleyici, durum, sure.Token);
            using var cevap = await JetonIste(kayitli, donus, kod, sir, sure.Token);
            return KisiyiOku(cevap.RootElement, kayitli.Id, nonce);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested) { throw new HesapHatasi("Google'dan zamanında cevap gelmedi. Yeniden dene."); }
        catch (HttpRequestException) { throw new HesapHatasi("Google'a ulaşılamadı. İnternet bağlantını kontrol et."); }
    }

    /// <summary>Bilgileri uydurma bir kodla dener: bilgiler doğruysa Google yalnızca kodu reddeder.</summary>
    public async Task Dene(GoogleIstemci yeni)
    {
        if (!yeni.Id.EndsWith(GoogleIstemci.IdSonu, StringComparison.Ordinal)) throw new HesapHatasi($"Client ID {GoogleIstemci.IdSonu} ile bitmeli.");
        if (yeni.Gizli == "") throw new HesapHatasi("Client secret'ı da yapıştır.");
        try
        {
            using var cevap = await _http.PostAsync(JetonAdresi, Form(yeni, "http://127.0.0.1:9004/", "deneme", Rastgele()));
            var hata = HataKodu(await cevap.Content.ReadAsStringAsync());
            if (hata is "invalid_client" or "unauthorized_client" or "deleted_client") throw new HesapHatasi("Google bu bilgileri tanımadı. Client ID ve Client secret'ı yeniden kopyala.");
            if (hata is not "invalid_grant") throw new HesapHatasi($"Google beklenmeyen bir cevap verdi ({hata}). Biraz sonra yeniden dene.");
        }
        catch (Exception hata) when (hata is HttpRequestException or OperationCanceledException) { throw new HesapHatasi("Google'a ulaşılamadı. İnternet bağlantını kontrol et."); }
    }

    private static HttpListener Dinle(out string adres)
    {
        // Boş bir kapı numarasını Windows seçer
        var bul = new TcpListener(IPAddress.Loopback, 0);
        bul.Start();
        adres = $"http://127.0.0.1:{((IPEndPoint)bul.LocalEndpoint).Port}/";
        bul.Stop();
        var dinleyici = new HttpListener();
        dinleyici.Prefixes.Add(adres);
        try { dinleyici.Start(); }
        catch (HttpListenerException) { throw new HesapHatasi("Google girişi başlatılamadı. Yeniden dene."); }
        return dinleyici;
    }

    private static async Task<string> KoduBekle(HttpListener dinleyici, string durum, CancellationToken iptal)
    {
        while (true)
        {
            var istek = await dinleyici.GetContextAsync().WaitAsync(iptal);
            var sorgu = istek.Request.QueryString;
            if (sorgu["state"] != durum) // tarayıcının simge isteği ya da bizim başlatmadığımız bir giriş
            {
                istek.Response.StatusCode = 404;
                istek.Response.Close();
                continue;
            }
            var kod = sorgu["code"];
            await SayfaGoster(istek.Response, kod is not null);
            if (kod is not null) return kod;
            throw new HesapHatasi(sorgu["error"] == "access_denied" ? "Google girişinden vazgeçildi." : "Google girişi tamamlanamadı. Yeniden dene.");
        }
    }

    private static async Task SayfaGoster(HttpListenerResponse cevap, bool oldu)
    {
        var (baslik, yazi) = oldu ? ("Giriş tamam", "Bu sekmeyi kapatıp otokarşı programına dönebilirsin.") : ("Giriş yapılmadı", "Programa dönüp yeniden deneyebilirsin.");
        var sayfa = Encoding.UTF8.GetBytes($"""
            <!doctype html><html lang="{(Dil.Ingilizce ? "en" : "tr")}"><meta charset="utf-8"><title>otokarşı</title>
            <body style="margin:0;height:100vh;display:grid;place-content:center;text-align:center;background:#0A0A0A;color:#F5F1E8;font-family:'Segoe UI',sans-serif">
            <h1 style="color:#D4AF37">{Dil.Cevir(baslik)}</h1><p>{Dil.Cevir(yazi)}</p></body></html>
            """);
        cevap.ContentType = "text/html; charset=utf-8";
        cevap.ContentLength64 = sayfa.Length;
        await cevap.OutputStream.WriteAsync(sayfa);
        cevap.Close();
    }

    private async Task<JsonDocument> JetonIste(GoogleIstemci kayitli, string donus, string kod, string sir, CancellationToken iptal)
    {
        using var cevap = await _http.PostAsync(JetonAdresi, Form(kayitli, donus, kod, sir), iptal);
        var metin = await cevap.Content.ReadAsStringAsync(iptal);
        if (!cevap.IsSuccessStatusCode)
            throw new HesapHatasi(HataKodu(metin) == "invalid_client" ? "Google girişinin ayarı geçersiz. Yönetici Client ID ve secret'ı yeniden girmeli." : "Google girişi tamamlanamadı. Yeniden dene.");
        try { return JsonDocument.Parse(metin); }
        catch (JsonException) { throw new HesapHatasi("Google'ın cevabı anlaşılamadı. Yeniden dene."); }
    }

    /// <summary>Kimlik jetonu doğrudan Google'dan HTTPS ile geldi; yine de kim için ve ne zaman verildiğine bakılır.</summary>
    private static GoogleKisi KisiyiOku(JsonElement cevap, string istemciId, string nonce)
    {
        try
        {
            using var jeton = JsonDocument.Parse(Coz(cevap.GetProperty("id_token").GetString()!.Split('.')[1]));
            var j = jeton.RootElement;
            var dogru = j.GetProperty("iss").GetString() is "https://accounts.google.com" or "accounts.google.com" && j.GetProperty("aud").GetString() == istemciId
                && j.GetProperty("nonce").GetString() == nonce && DateTimeOffset.FromUnixTimeSeconds(j.GetProperty("exp").GetInt64()) > DateTimeOffset.UtcNow.AddMinutes(-5);
            if (!dogru) throw new HesapHatasi("Google'ın cevabı doğrulanamadı. Yeniden dene.");
            return new GoogleKisi(j.GetProperty("sub").GetString()!, j.TryGetProperty("name", out var ad) ? ad.GetString() ?? "" : "");
        }
        catch (Exception hata) when (hata is JsonException or KeyNotFoundException or IndexOutOfRangeException or FormatException or InvalidOperationException or NullReferenceException)
        {
            throw new HesapHatasi("Google'ın cevabı anlaşılamadı. Yeniden dene.");
        }
    }

    private static FormUrlEncodedContent Form(GoogleIstemci kayitli, string donus, string kod, string sir) => new(new Dictionary<string, string>
    {
        ["client_id"] = kayitli.Id, ["client_secret"] = kayitli.Gizli, ["code"] = kod, ["code_verifier"] = sir, ["grant_type"] = "authorization_code", ["redirect_uri"] = donus
    });

    private static string HataKodu(string metin)
    {
        try
        {
            using var j = JsonDocument.Parse(metin);
            return j.RootElement.TryGetProperty("error", out var h) && h.ValueKind == JsonValueKind.String ? h.GetString()! : "bilinmiyor";
        }
        catch (JsonException) { return "bilinmiyor"; }
    }

    private static string Sorgu(params (string Ad, string Deger)[] alanlar) => string.Join("&", alanlar.Select(a => $"{a.Ad}={Uri.EscapeDataString(a.Deger)}"));
    private static string Rastgele() => Kodla(RandomNumberGenerator.GetBytes(32));
    private static string Kodla(byte[] veri) => Convert.ToBase64String(veri).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static byte[] Coz(string metin) => Convert.FromBase64String(metin.Replace('-', '+').Replace('_', '/').PadRight((metin.Length + 3) / 4 * 4, '='));
}
