using System.Globalization;

namespace OtoKarsi.Veri;

public enum TalepDurumu { Bekliyor, Kabul, Red, Iptal, Tamamlandi }

/// <summary>Müşterinin bir ilan için gönderdiği kiralama ya da satın alma talebi. Ödeme programda alınmaz, kurumda yapılır.</summary>
public class Talep
{
    public const int EnUzunKiralama = 90;

    public int Id { get; set; }
    /// <summary>İlan sonradan silinirse boş kalır, talep geçmişte durur.</summary>
    public int? IlanId { get; set; }
    public int KullaniciId { get; set; }
    public KullaniciHesabi? Kullanici { get; set; }
    public int KurumId { get; set; }
    public KurumHesabi? Kurum { get; set; }
    public Degerlendirme? Degerlendirme { get; set; }

    public IlanTuru Tur { get; set; }
    /// <summary>İlanın talep anındaki kısa adı.</summary>
    public string Baslik { get; set; } = "";
    /// <summary>Aracın alınacağı ve geri verileceği gün. Satın almada boştur.</summary>
    public DateOnly? Baslangic { get; set; }
    public DateOnly? Bitis { get; set; }
    /// <summary>Kiralıkta toplam tutar, satılıkta önerilen fiyat.</summary>
    public decimal Tutar { get; set; }
    /// <summary>Kurumun müşteriyi arayacağı numara.</summary>
    public string Telefon { get; set; } = "";
    public string Not { get; set; } = "";
    public string Cevap { get; set; } = "";
    public TalepDurumu Durum { get; set; }
    /// <summary>Müşteri kurumun son cevabını gördü mü?</summary>
    public bool Goruldu { get; set; } = true;
    public DateTime Tarih { get; set; } = DateTime.UtcNow;

    public static int GunSayisi(DateOnly baslangic, DateOnly bitis) => bitis.DayNumber - baslangic.DayNumber;
    public static bool Cakisir(DateOnly b1, DateOnly s1, DateOnly b2, DateOnly s2) => b1 < s2 && b2 < s1;

    public string TurAdi => Tur == IlanTuru.Kiralik ? "Kiralama" : "Satın alma";
    public string DurumAdi => Durum switch
    {
        TalepDurumu.Kabul => "Kabul edildi", TalepDurumu.Red => "Reddedildi", TalepDurumu.Iptal => "İptal edildi",
        TalepDurumu.Tamamlandi => "Tamamlandı", _ => "Cevap bekliyor"
    };
    public string TarihAraligi => Baslangic is { } b && Bitis is { } s ? $"{b:dd.MM.yyyy} - {s:dd.MM.yyyy}" : "";
    public string TutarMetni => $"₺ {Tutar.ToString("N0", CultureInfo.GetCultureInfo("tr-TR"))}";
    public string MusteriAdi => Kullanici?.AdSoyad ?? "";
    public string KurumAdi => Kurum?.Unvan ?? "";

    public bool IptalEdilebilir => Durum is TalepDurumu.Bekliyor or TalepDurumu.Kabul;
    public bool Puanlanabilir => Durum == TalepDurumu.Tamamlandi && Degerlendirme is null;
}

/// <summary>Tamamlanan bir işten sonra müşterinin kuruma verdiği puan. Her talep için bir tane olur.</summary>
public class Degerlendirme
{
    public int TalepId { get; set; }
    public int KurumId { get; set; }
    public int Puan { get; set; }
    public string Yorum { get; set; } = "";
    public string Yazan { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
    public string Yildizlar => new string('★', Puan) + new string('☆', 5 - Puan);
}

public class Favori
{
    public int KullaniciId { get; set; }
    public int IlanId { get; set; }
    public Ilan? Ilan { get; set; }
}

/// <summary>Müşteri ile kurum arasındaki yazışmanın bir satırı.</summary>
public class Mesaj
{
    public const int EnUzun = 1000;

    public int Id { get; set; }
    public int KullaniciId { get; set; }
    public KullaniciHesabi? Kullanici { get; set; }
    public int KurumId { get; set; }
    public KurumHesabi? Kurum { get; set; }
    public bool KurumYazdi { get; set; }
    /// <summary>Mesaj bir ilandan yazıldıysa ilanın adı.</summary>
    public string Konu { get; set; } = "";
    public string Metin { get; set; } = "";
    public bool Okundu { get; set; }
    public DateTime Tarih { get; set; } = DateTime.UtcNow;
}

/// <summary>Mesajlar sayfasının solundaki satır.</summary>
public record Konusma(int KarsiId, string KarsiAdi, string SonMesaj, DateTime Tarih, int Okunmamis);

/// <summary>Kurum panelinin üstündeki sayılar.</summary>
public record KurumOzeti(int Ilan, int Yayinda, int Goruntulenme, int Favori, int BekleyenTalep, int OkunmamisMesaj, decimal Ciro,
    double? Puan, int PuanSayisi, IReadOnlyList<(string Ay, int Kiralama, int Satis)> Aylar);

public record KurumPuani(double Ortalama, int Sayi)
{
    public string Metin => $"★ {Ortalama.ToString("0.0", CultureInfo.GetCultureInfo("tr-TR"))} ({Sayi} yorum)";
}
