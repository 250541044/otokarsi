using System.Net.Sockets;
using System.Text.RegularExpressions;
using Npgsql;

namespace OtoKarsi.Veri;

/// <summary>Ortak veritabanına ulaşılamadı. Mesajı kullanıcıya olduğu gibi gösterilebilir.</summary>
public class BaglantiHatasi(string mesaj) : KayitHatasi(mesaj)
{
    /// <summary>Hata bağlantıyla ilgiliyse anlaşılır karşılığını, değilse null döner.</summary>
    public static BaglantiHatasi? Cevir(Exception hata)
    {
        var genel = false;
        for (var h = hata; h is not null; h = h.InnerException)
        {
            if (h is BaglantiHatasi hazir) return hazir;
            if (h is PostgresException { SqlState: "28P01" or "28000" }) return new("Veritabanı şifresi yanlış.");
            if (h is PostgresException p && p.MessageText.Contains("tenant", StringComparison.OrdinalIgnoreCase))
                return new("Bu adreste böyle bir proje yok. Adresi Supabase'den yeniden kopyala.");
            if (h is SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData })
                return new("Sunucu bulunamadı. İnternetini denetle; adres \"db.\" ile başlıyorsa Supabase'deki Session pooler adresini kullan.");
            genel |= h is TimeoutException or SocketException or NpgsqlException { IsTransient: true }; // içteki hata daha açık olabilir
        }
        return genel ? new("Ortak veritabanına ulaşılamadı. İnternetini denetleyip yeniden dene.") : null;
    }
}

/// <summary>Supabase'in verdiği adresi ve ayrı yazılan şifreyi programın kullanacağı bağlantı dizesine çevirir.</summary>
public static partial class OrtakBaglanti
{
    // postgresql://kullanici:[YOUR-PASSWORD]@sunucu:5432/postgres
    [GeneratedRegex(@"^postgres(?:ql)?://(?<kullanici>[^:@/]+)(?::(?<sifre>.*))?@(?<sunucu>[^:@/]+)(?::(?<kapi>\d{1,5}))?/(?<ad>[^?\s]+)", RegexOptions.IgnoreCase)]
    private static partial Regex AdresBicimi();

    public static string Olustur(string adres, string sifre)
    {
        var parca = AdresBicimi().Match(adres.Trim().Trim('"', '\''));
        if (!parca.Success) throw new BaglantiHatasi("Adres \"postgresql://\" ile başlamalı. Supabase'de Connect düğmesinden kopyala.");
        var adrestekiSifre = parca.Groups["sifre"].Value;
        if (sifre == "" && adrestekiSifre != "" && !adrestekiSifre.StartsWith('[')) sifre = Uri.UnescapeDataString(adrestekiSifre);
        if (sifre == "") throw new BaglantiHatasi("Veritabanı şifresini yaz.");

        var sunucu = parca.Groups["sunucu"].Value;
        return new NpgsqlConnectionStringBuilder
        {
            Host = sunucu,
            Port = parca.Groups["kapi"].Success ? int.Parse(parca.Groups["kapi"].Value) : 5432,
            Database = parca.Groups["ad"].Value,
            Username = Uri.UnescapeDataString(parca.Groups["kullanici"].Value),
            Password = sifre,
            SslMode = sunucu is "localhost" or "127.0.0.1" ? SslMode.Prefer : SslMode.Require, // internette hep şifreli
            Timeout = 10,
            CommandTimeout = 20,
            KeepAlive = 30,
            ConnectionIdleLifetime = 60,
            MaxPoolSize = 4, // ücretsiz planda toplam bağlantı sayısı sınırlı
            ApplicationName = "otokarsi"
        }.ConnectionString;
    }

    /// <summary>Ekranda gösterilebilecek kısmı: sunucu adı. Şifre ve kullanıcı adı yer almaz.</summary>
    public static string Sunucu(string baglanti) => new NpgsqlConnectionStringBuilder(baglanti).Host ?? "";
}
