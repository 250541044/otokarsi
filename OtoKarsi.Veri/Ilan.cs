using System.Globalization;

namespace OtoKarsi.Veri;

public enum Vites { Manuel, Otomatik }

/// <summary>Bir rent a car'ın listedeki bir araç modeli için verdiği kiralama ilanı.</summary>
public class Ilan
{
    public const int EnEskiYil = 1980;
    /// <summary>Tur sütununun değeri. Programda satış da varken eklenen "Satilik" kayıtlar silinmez, okunmaz.</summary>
    internal const string Kiralik = "Kiralik";
    public static readonly IReadOnlyList<string> Renkler =
        ["Bej", "Beyaz", "Bordo", "Gri", "Gümüş", "Kahverengi", "Kırmızı", "Lacivert", "Mavi", "Mor", "Sarı", "Siyah", "Turuncu", "Yeşil"];

    public static readonly IReadOnlyList<string> Cekisler = ["Önden çekiş", "Arkadan itiş", "4x4"];
    public static readonly IReadOnlyList<string> HasarDurumlari = ["Hasarsız", "Boyalı", "Değişen parçalı", "Ağır hasar kayıtlı"];
    public static readonly IReadOnlyList<string> DonanimSecenekleri =
        ["Klima", "Sunroof", "Geri görüş kamerası", "Park sensörü", "Navigasyon", "CarPlay / Android Auto", "Bluetooth", "Hız sabitleyici",
         "Isıtmalı koltuk", "Deri koltuk", "Anahtarsız çalıştırma", "Elektrikli bagaj", "ISOFIX", "Çocuk koltuğu", "Kış lastiği"];
    private const char Ayrac = '|';

    public int Id { get; set; }
    public int AracId { get; set; }
    public int KurumId { get; set; }
    public KurumHesabi? Kurum { get; set; }

    internal string Tur { get; private set; } = Kiralik;
    public int Yil { get; set; }
    public int Kilometre { get; set; }
    /// <summary>Günlük kira.</summary>
    public decimal Fiyat { get; set; }
    public string Yakit { get; set; } = "";
    public Vites Vites { get; set; }
    public string Renk { get; set; } = "";
    /// <summary>Donanım paketi. İsteğe bağlı.</summary>
    public string Donanim { get; set; } = "";
    public string Sehir { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public bool Yayinda { get; set; } = true;
    /// <summary>İlanın kurum dışındaki kişilerce kaç kez açıldığı.</summary>
    public int? Goruntulenme { get; internal set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;

    /// <summary>0 ise fotoğraf yok. Fotoğraf her değiştiğinde bir artar.</summary>
    public int FotografNo { get; internal set; }
    internal IlanFotografi? Fotograf { get; set; }

    // Ayrıntılar. Boş değer "yok" demek değildir: kurum yazmamıştır, ekranda "belirtilmedi" görünür.
    public int? Koltuk { get; set; }
    /// <summary>Bagaj hacmi, litre.</summary>
    public int? Bagaj { get; set; }
    /// <summary>100 km'de litre, elektrikli araçta kWh.</summary>
    public double? Tuketim { get; set; }
    /// <summary>Bu aracın gerçek gücü. Yazılmamışsa katalogdaki örnek değer kullanılır.</summary>
    public int? Beygir { get; set; }
    public string? Cekis { get; set; }
    public string? Hasar { get; set; }
    /// <summary>Donanımların veritabanındaki hâli, "|" ile ayrılmış.</summary>
    public string? DonanimListesi { get; set; }

    // Kiralama koşulları
    /// <summary>Günde gidilebilecek yol. 0 sınırsız demektir.</summary>
    public int? GunlukKm { get; set; }
    /// <summary>0 depozito alınmadığını gösterir.</summary>
    public decimal? Depozito { get; set; }
    public int? EnAzYas { get; set; }
    public int? EnAzEhliyetYili { get; set; }

    /// <summary>Araçta bulunduğu işaretlenen donanımlar. Hiç işaretlenmemişse null: bilinmiyor.</summary>
    public IReadOnlyList<string>? Donanimlar
    {
        get => DonanimListesi?.Split(Ayrac);
        set => DonanimListesi = value is { Count: > 0 } ? string.Join(Ayrac, value) : null;
    }

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public string? TuketimMetni => Tuketim is { } t ? $"{t.ToString("0.#", Turkce)} {(Yakit == "Elektrikli" ? "kWh" : "L")}/100 km" : null;

    /// <summary>Ayrıntıların ekranda ve yapay zekâya giden listede görünen hâli. Kurumun yazmadığı bilginin değeri null'dır.</summary>
    public IEnumerable<(string Ad, string? Deger)> Ayrintilar()
    {
        yield return ("Koltuk sayısı", Koltuk?.ToString());
        yield return ("Bagaj", Bagaj is { } b ? $"{b} litre" : null);
        yield return ("Tüketim", TuketimMetni);
        yield return ("Çekiş", Cekis);
        yield return ("Hasar durumu", Hasar);
        yield return ("Günlük km sınırı", GunlukKm is { } km ? km == 0 ? "Sınırsız" : $"{km} km" : null);
        yield return ("Depozito", Depozito is { } d ? d == 0 ? "Yok" : $"₺ {d.ToString("N0", Turkce)}" : null);
        yield return ("En az yaş", EnAzYas?.ToString());
        yield return ("En az ehliyet yılı", EnAzEhliyetYili is { } yil ? $"{yil} yıl" : null);
    }

    /// <summary>Kartlardaki kısa satır: "5 koltuk · 470 L bagaj · 4,1 L/100 km". Bilinen yoksa boş.</summary>
    public string KisaAyrinti => string.Join(" · ", new[] { Koltuk is { } k ? $"{k} koltuk" : null, Bagaj is { } b ? $"{b} L bagaj" : null, TuketimMetni }.OfType<string>());

    public string FiyatMetni => $"₺ {Fiyat:N0} / gün";

    /// <summary>Araç şu an bir müşteride. Kabul edilmiş kiralamalardan bulunur, ilanla birlikte okunur.</summary>
    public bool Kirada { get; internal set; }
    /// <summary>Kiradaki aracın yeniden alınabileceği gün. Araç gününde dönmediyse boştur.</summary>
    public DateOnly? BosalacagiGun { get; internal set; }
    /// <summary>"Müsait", "Kirada, 5 Ocak'ta boşalıyor" ya da yayından kaldırıldıysa "Yayında değil".</summary>
    public string DurumAdi => !Yayinda ? "Yayında değil" : !Kirada ? "Müsait" : BosalacagiGun is not { } gun ? "Kirada, dönüşü gecikti"
        : gun <= DateOnly.FromDateTime(DateTime.Today) ? "Kirada, bugün boşalıyor" : $"Kirada, {gun.ToString("d MMMM", Turkce)}'{AyEki(gun.Month)} boşalıyor";

    private static string AyEki(int ay) => ay switch { 1 or 2 or 3 or 5 or 8 => "ta", 4 or 6 or 7 or 11 or 12 => "da", _ => "de" };

    /// <summary>Eksik ya da yanlış alanlar. Boşsa ilan kaydedilebilir.</summary>
    public IEnumerable<(string Alan, string Mesaj)> Hatalar()
    {
        if (AracId == 0) yield return (nameof(AracId), "Listeden bir model seç.");
        if (Yakit == "") yield return (nameof(Yakit), "Yakıt seç.");
        if (Yil < EnEskiYil || Yil > DateTime.Now.Year + 1) yield return (nameof(Yil), $"Yıl {EnEskiYil} ile {DateTime.Now.Year + 1} arasında olmalı.");
        if (Kilometre < 0) yield return (nameof(Kilometre), "Kilometre 0'dan küçük olamaz.");
        if (Renk == "") yield return (nameof(Renk), "Renk seç.");
        if (Fiyat <= 0) yield return (nameof(Fiyat), "Günlük fiyat 0'dan büyük olmalı.");
        if (Sehir == "") yield return (nameof(Sehir), "Şehir seç.");
        if (Koltuk is < 1 or > 20) yield return (nameof(Koltuk), "Koltuk sayısı 1 ile 20 arasında olmalı. Bilmiyorsan boş bırak.");
        if (Bagaj is < 1 or > 20_000) yield return (nameof(Bagaj), "Bagaj hacmi 1 ile 20.000 litre arasında olmalı. Bilmiyorsan boş bırak.");
        if (Tuketim is <= 0 or > 60) yield return (nameof(Tuketim), "Tüketim 0 ile 60 arasında olmalı. Bilmiyorsan boş bırak.");
        if (Beygir is < 1 or > 2500) yield return (nameof(Beygir), "Beygir 1 ile 2.500 arasında olmalı. Bilmiyorsan boş bırak.");
        if (Depozito < 0) yield return (nameof(Depozito), "Depozito 0'dan küçük olamaz.");
        if (EnAzYas is < 18 or > 80) yield return (nameof(EnAzYas), "Yaş 18 ile 80 arasında olmalı. Sınır yoksa boş bırak.");
        if (EnAzEhliyetYili is < 0 or > 30) yield return (nameof(EnAzEhliyetYili), "Ehliyet yılı 0 ile 30 arasında olmalı.");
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
    /// <summary>Yalnızca şu an kirada olmayanlar.</summary>
    public bool Musait { get; set; }
    public string? Marka { get; set; }
    public string? Model { get; set; }
    public string? Sehir { get; set; }
    public decimal? FiyatMax { get; set; }
    public IlanSiralama Siralama { get; set; }

    public List<Ilan> Uygula(IEnumerable<Ilan> ilanlar, AracDeposu araclar)
    {
        var sonuc = ilanlar.Where(i => araclar.Bul(i.AracId) is { } arac &&
            (!Musait || !i.Kirada) &&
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
