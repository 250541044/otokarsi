namespace OtoKarsi.Vitrin;

/// <summary>Tasarımın gece ve gündüz renkleri. Hem vitrin sayfaları hem DevExpress ekranları buradan okur.</summary>
public static class Renkler
{
    public static bool Gece { get; private set; } = true;

    private static readonly Dictionary<string, (string Gece, string Gunduz)> Tablo = new()
    {
        ["Zemin"] = ("#0A0A0A", "#FAF6EC"), ["Bant"] = ("#0F0F0F", "#F3ECDC"), ["Yuzey"] = ("#111111", "#FFFFFF"),
        ["Yuzey2"] = ("#141414", "#FFFFFF"), ["Yuzey3"] = ("#1C1C1C", "#F2EBDC"),
        ["Cizgi"] = ("#1E1E1E", "#ECE3D0"), ["Cizgi2"] = ("#242424", "#E6DCC6"), ["Cizgi3"] = ("#2C2C2C", "#DDD1B8"), ["Cizgi4"] = ("#3D3D3D", "#CDBF9F"),
        ["Metin"] = ("#F5F1E8", "#1A1712"), ["Metin2"] = ("#D2CEC4", "#4A4337"), ["Metin3"] = ("#ABA79E", "#5E5646"), ["Soluk"] = ("#918D85", "#6F6756"),
        ["Vurgu"] = ("#D4AF37", "#D4AF37"), ["VurguAcik"] = ("#E6C45C", "#E6C45C"), ["VurguYazi"] = ("#D4AF37", "#75601E"), ["Siyah"] = ("#0A0A0A", "#0A0A0A"),
        ["Musait"] = ("#7BC48A", "#2E7D43"), ["Kirada"] = ("#E0A458", "#8A5A12"), ["Uyari"] = ("#EE8A7A", "#B3392B")
    };

    public static IEnumerable<string> Adlar => Tablo.Keys;

    public static string Kod(string ad) => Gece ? Tablo[ad].Gece : Tablo[ad].Gunduz;

    internal static void Sec(bool gece) => Gece = gece;
}
