namespace OtoKarsi.Veri;

public enum IlanTuru { Satilik, Kiralik }
public enum Vites { Manuel, Otomatik }

/// <summary>Bir kurumun listedeki bir araç modeli için verdiği ilan.</summary>
public class Ilan
{
    public const int EnEskiYil = 1980;
    public static readonly IReadOnlyList<string> Renkler =
        ["Bej", "Beyaz", "Bordo", "Gri", "Gümüş", "Kahverengi", "Kırmızı", "Lacivert", "Mavi", "Mor", "Sarı", "Siyah", "Turuncu", "Yeşil"];

    public int Id { get; set; }
    public int AracId { get; set; }
    public int KurumId { get; set; }
    public KurumHesabi? Kurum { get; set; }

    public IlanTuru Tur { get; set; }
    public int Yil { get; set; }
    public int Kilometre { get; set; }
    /// <summary>Satılıkta toplam, kiralıkta günlük fiyat.</summary>
    public decimal Fiyat { get; set; }
    public string Yakit { get; set; } = "";
    public Vites Vites { get; set; }
    public string Renk { get; set; } = "";
    /// <summary>Donanım paketi. İsteğe bağlı.</summary>
    public string Donanim { get; set; } = "";
    public string Sehir { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public bool Yayinda { get; set; } = true;
    public DateTime Tarih { get; set; } = DateTime.UtcNow;

    /// <summary>0 ise fotoğraf yok. Fotoğraf her değiştiğinde bir artar.</summary>
    public int FotografNo { get; internal set; }
    internal IlanFotografi? Fotograf { get; set; }

    public string TurAdi => Tur == IlanTuru.Satilik ? "Satılık" : "Kiralık";
    public string FiyatMetni => Tur == IlanTuru.Satilik ? $"₺ {Fiyat:N0}" : $"₺ {Fiyat:N0} / gün";

    /// <summary>Eksik ya da yanlış alanlar. Boşsa ilan kaydedilebilir.</summary>
    public IEnumerable<(string Alan, string Mesaj)> Hatalar()
    {
        if (AracId == 0) yield return (nameof(AracId), "Listeden bir model seç.");
        if (Yakit == "") yield return (nameof(Yakit), "Yakıt seç.");
        if (Yil < EnEskiYil || Yil > DateTime.Now.Year + 1) yield return (nameof(Yil), $"Yıl {EnEskiYil} ile {DateTime.Now.Year + 1} arasında olmalı.");
        if (Kilometre < 0) yield return (nameof(Kilometre), "Kilometre 0'dan küçük olamaz.");
        if (Renk == "") yield return (nameof(Renk), "Renk seç.");
        if (Fiyat <= 0) yield return (nameof(Fiyat), "Fiyat 0'dan büyük olmalı.");
        if (Sehir == "") yield return (nameof(Sehir), "Şehir seç.");
    }
}

/// <summary>Fotoğraf ayrı tabloda durur, ilan listesi açılırken yüklenmez.</summary>
public class IlanFotografi
{
    public int IlanId { get; set; }
    public byte[] Veri { get; set; } = [];
}

public enum IlanSiralama { Yeni, FiyatArtan, FiyatAzalan, KilometreArtan }

/// <summary>İlanlar sayfasındaki seçimler. Boş bırakılan alan filtrelemez.</summary>
public class IlanFiltre
{
    public IlanTuru? Tur { get; set; }
    public string? Marka { get; set; }
    public string? Model { get; set; }
    public string? Sehir { get; set; }
    public decimal? FiyatMax { get; set; }
    public IlanSiralama Siralama { get; set; }

    public List<Ilan> Uygula(IEnumerable<Ilan> ilanlar, AracDeposu araclar)
    {
        var sonuc = ilanlar.Where(i => araclar.Bul(i.AracId) is { } arac &&
            (Tur is null || i.Tur == Tur) &&
            (string.IsNullOrEmpty(Marka) || arac.Marka == Marka) &&
            (string.IsNullOrEmpty(Model) || arac.Model == Model) &&
            (string.IsNullOrEmpty(Sehir) || i.Sehir == Sehir) &&
            (FiyatMax is null || i.Fiyat <= FiyatMax));
        return (Siralama switch
        {
            IlanSiralama.FiyatArtan => sonuc.OrderBy(i => i.Fiyat),
            IlanSiralama.FiyatAzalan => sonuc.OrderByDescending(i => i.Fiyat),
            IlanSiralama.KilometreArtan => sonuc.OrderBy(i => i.Kilometre),
            _ => sonuc.OrderByDescending(i => i.Tarih)
        }).ToList();
    }
}
