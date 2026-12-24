using System.Text.Json.Serialization;

namespace OtoKarsi.Veri;

/// <summary>Bir araç modeli. Fiyat ve teknik değerler örnek veridir.</summary>
public class Arac
{
    public int Id { get; set; }
    public string Marka { get; set; } = "";
    public string Model { get; set; } = "";
    public string Ulke { get; set; } = "";
    public string Kasa { get; set; } = "";
    public List<string> Yakitlar { get; set; } = [];
    public decimal Fiyat { get; set; }
    public int Beygir { get; set; }

    /// <summary>0-100 km/s hızlanma süresi (saniye).</summary>
    public double SifirYuz { get; set; }

    /// <summary>Elektrikli menzil (km). Elektrikli değilse 0.</summary>
    public int Menzil { get; set; }

    public string UretimYeri { get; set; } = "";
    public string Resim { get; set; } = "";
    public string Logo { get; set; } = "";
    public string FotografKunyesi { get; set; } = "";

    [JsonIgnore] public string TamAd => $"{Marka} {Model}";
    [JsonIgnore] public string YakitMetni => string.Join(", ", Yakitlar);
    [JsonIgnore] public string ResimYolu => Path.Combine(AracDeposu.KaynakKlasoru, "Resimler", Resim);
    [JsonIgnore] public string LogoYolu => Path.Combine(AracDeposu.KaynakKlasoru, "Logolar", Logo);
}
