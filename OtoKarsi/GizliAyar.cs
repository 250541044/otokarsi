using System.Security.Cryptography;
using System.Text;

namespace OtoKarsi;

/// <summary>Bağlantı bilgisi gibi gizli ayarları bu bilgisayarda şifreli saklar. Yalnızca aynı Windows kullanıcısı çözebilir.</summary>
public static class GizliAyar
{
    public const string OrtakBaglanti = "ortak-baglanti", GeminiAnahtari = "gemini-anahtari";

    public static string? Oku(string anahtar)
    {
        if (Uygulama.Yerel.Ayarlar.Oku(anahtar) is not { Length: > 0 } sifreli) return null;
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(sifreli), null, DataProtectionScope.CurrentUser)); }
        catch (Exception hata) when (hata is CryptographicException or FormatException) { return null; } // dosya başka bilgisayardan gelmiş olabilir
    }

    /// <summary>null verilirse ayar silinir.</summary>
    public static void Yaz(string anahtar, string? deger) => Uygulama.Yerel.Ayarlar.Yaz(anahtar,
        deger is null ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(deger), null, DataProtectionScope.CurrentUser)));
}
