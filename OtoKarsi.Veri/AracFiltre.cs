namespace OtoKarsi.Veri;

public enum Siralama { Onerilen, FiyatArtan, FiyatAzalan, Beygir, Hizlanma, Menzil }

/// <summary>Arama ekranındaki seçimler. Boş bırakılan alan filtrelemez.</summary>
public class AracFiltre
{
    public string Metin { get; set; } = "";
    public string? Marka { get; set; }
    public string? Model { get; set; }
    public HashSet<string> Ulkeler { get; set; } = [];
    public HashSet<string> Kasalar { get; set; } = [];
    public HashSet<string> Yakitlar { get; set; } = [];
    public decimal? FiyatMin { get; set; }
    public decimal? FiyatMax { get; set; }
    public int? BeygirMin { get; set; }
    public double? SifirYuzMax { get; set; }
    public int? MenzilMin { get; set; }
    public Siralama Siralama { get; set; } = Siralama.Onerilen;
}
