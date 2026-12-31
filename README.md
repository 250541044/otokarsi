# otokarşı

Araçları yan yana karşılaştıran Windows masaüstü programı. Nesne Tabanlı Programlama dersi dönem projesidir.

![Ana sayfa](docs/ekranlar/ana-sayfa.png)

## Neler yapıyor?

- **Katalog:** 191 modelin bilgileri; ilanı olan modelden ilanlarına geçiş, marka, ülke, kasa, yakıt, fiyat ve teknik değerlere göre arama
- **Karşılaştır:** en fazla üç aracı tablo ve grafiklerle yan yana gösterme, daha iyi değeri işaretleme ve önceliğe göre "Bence bu" önerisi. Araçlar fotoğraflı seçim penceresinden marka, kasa ve ada göre seçilir; hazır karşılaştırmalar ve rakip önerileri vardır
- **Markalar:** 40 markanın sayfası ve modelleri
- **Hesaplar:** kullanıcı girişi ile kurum ve yönetici girişi ayrı pencerelerdedir. Kurum hesapları yönetici onayından geçer. Kullanıcılar Google hesabıyla da girebilir. Herkes şifresini kendisi değiştirebilir, unutana yönetici yeni şifre verir
- **İlanlar:** onaylı rent a car'lar günlük kiralık ilan verir, programda araç satılmaz. Her ilanda aracın müsait mi kirada mı olduğu ve ne zaman boşalacağı yazar. Marka ve model listeden seçilir; koltuk, bagaj, tüketim, çekiş, hasar durumu, donanım ve kiralama koşulları yazılabilir. Herkes ilanları marka, model, şehir, günlük fiyat ve müsaitliğe göre süzebilir
- **Kiralama:** kullanıcı ilandan tarih seçip kiralama isteği gönderir, kurum kabul eder veya reddeder. Dolu günler yeniden kiralanamaz. Teslim bekleyen, kirada olan, bugün dönecek ve geciken araçlar panelde görünür. Programda ödeme alınmaz, ödeme kurumda yapılır
- **Sohbet:** müşteri ile rent a car program içinden yazışır. Konuşulan aracın kartı, süren kiralama, okundu işareti ve hazır sorular vardır; açık sohbete yeni mesaj birkaç saniyede kendiliğinden gelir
- **Hesabım:** kullanıcının talepleri, favori ilanları ve kurumlarla mesajları; tamamlanan işlemden sonra puan ve yorum
- **Panelim:** kurumun özet sayıları ve son 6 ayın grafiği, gelen talepler, ilanları, mesajları, yorumları ve kurum bilgileri; talepleri Excel dosyasına aktarma
- **Şehrine göre öneri:** 81 ilin canlı hava durumu, yedi günlük tahmini ve son iki yılın iklim verisine göre araç önerisi
- **Türkiye haritası:** seçilen ilin fotoğraflı önemli yerleri ve iklimine, yollarına göre uygun araç tipi (SUV, sedan, hatchback, station wagon) ile aranacak özellikler
- **Rent a car haritası:** araç kiralama yerleri sokak haritasında adresi, telefonu ve yol tarifiyle; kayıtlı kurumlar kendi yerini haritada işaretler
- **otokarşı AI:** bütçe, şehir ve ihtiyaca göre Google Gemini ile araç önerisi. Gemini serbest yazılan isteği şartlara çevirir ("debriyajla uğraşmak istemiyorum" → otomatik vites); renk, vites, yakıt, kasa, marka, yıl, kilometre, güç ve bütçeyi program kayıtlarla denetler ve yalnızca uyan araçlardan seçim yaptırır. Gemini'nin yazdığı neden kayda uymuyorsa gösterilmez
- **Yönetim:** yönetici için araç ekleme, düzenleme, silme, kurum başvuruları, veritabanı ve yapay zeka ayarları
- **Ortak veritabanı:** hesaplar ve ilanlar internetteki PostgreSQL veritabanında tutulabilir; internet yoksa program bilgisayardaki kayıtlarla açılır
- Türkçe ve İngilizce dil seçeneği (menüdeki TR | EN)
- Gece ve gündüz modu

| Katalog | Karşılaştır |
| --- | --- |
| ![Katalog](docs/ekranlar/arama.png) | ![Karşılaştır](docs/ekranlar/karsilastirma.png) |

| Türkiye haritası |
| --- |
| ![Türkiye haritası](docs/ekranlar/turkiye.png) |

| Rent a car haritası |
| --- |
| ![Rent a car haritası](docs/ekranlar/rent-a-car.png) |

| Kurum paneli | İngilizce ilanlar |
| --- | --- |
| ![Kurum paneli](docs/ekranlar/panel.png) | ![İngilizce ilanlar](docs/ekranlar/ingilizce.png) |

| Kullanıcı girişi | Kurumsal giriş |
| --- | --- |
| ![Kullanıcı girişi](docs/ekranlar/giris.png) | ![Kurumsal giriş](docs/ekranlar/kurumsal-giris.png) |

## Sırada ne var?

- [x] Kurumların ilan verebilmesi
- [x] Yapay zeka ile bütçeye ve ilanlara göre araç önerisi (Google Gemini)
- [x] Şehrin gerçek hava durumuna göre öneri
- [x] Türkiye haritası: önemli yerler ve ile uygun araç tipi
- [x] Haritada araç kiralama yerleri
- [x] Kiralama talepleri, müsaitlik ve gecikme takibi, favoriler, mesajlar, puan ve yorum
- [x] Google ile giriş
- [x] Türkçe ve İngilizce dil seçeneği

## Çalıştırma

**Gerekenler:** Windows 10 veya 11 (64 bit), [.NET 11 SDK](https://dotnet.microsoft.com/download) ve ilk derlemede internet. DevExpress ve öbür paketler NuGet.org'dan kendiliğinden iner, ayrı bir veritabanı kurmak gerekmez.

1. Bu sayfada **Code → Download ZIP** ile projeyi indir ve kısa adlı bir klasöre çıkar, örneğin `C:\otokarsi`.
2. `Programi-Ac.cmd` dosyasına çift tıkla ya da `OtoKarsi.slnx` dosyasını Visual Studio 2026 ile açıp F5'e bas. İlk derleme birkaç dakika sürebilir.
3. **İlanlar** sayfasında **Örnek ilanları yükle** düğmesine bas. 14 örnek ilan ile bir müşteri ve iki rent a car hesabı eklenir. Hesapların şifresi o anda rastgele üretilir ve ekranda gösterilir.
4. **Yönetim** sayfası ilk girişte bir yönetici hesabı açmanı ister.

Veritabanı ilk açılışta kendiliğinden oluşur. Yapay zeka önerisi, Google ile giriş ve ortak veritabanı kendi anahtarlarını ister, aşağıda anlatılıyor. Öbür bölümler anahtarsız çalışır.

| Belirti | Çözüm |
| --- | --- |
| `NETSDK1045`: .NET 11 hedeflenemiyor | .NET 11 SDK'yı kur, Visual Studio'yu güncelle |
| `DX1000` uyarısı ya da açılışta DevExpress penceresi | Proje DevExpress'in deneme sürümüyle geliştirildi. Pencereyi kapatınca program açılır |
| Paketler inmiyor | İnternet bağlantısını kontrol edip yeniden derle |
| "Yol çok uzun" hatası | Projeyi `C:\otokarsi` gibi kısa bir klasöre taşı |

**.NET kurmadan çalışan sürüm:** `Exe-Yap.cmd`, programı `cikti\otokarsi` klasörüne .NET ile birlikte hazırlar; o klasördeki `OtoKarsi.exe` doğrudan açılır. DevExpress deneme sürümünün dosyalarını içerdiği için bu depoda paylaşılmaz.

**Ortak veritabanına bağlanmak (isteğe bağlı):** [Supabase](https://supabase.com) üzerinde ücretsiz bir proje aç, Connect bölümünden Session pooler adresini kopyala. Programda Yönetim → Veritabanı sekmesine adresi ve veritabanı şifresini yaz. Tablolar ilk bağlantıda kurulur. Bağlantı bilgisi koda ya da bu depoya yazılmaz, bilgisayarda Windows hesabına bağlı olarak şifrelenir (DPAPI).

Program veritabanına doğrudan bağlandığı için bu bilgiyi yalnızca güvendiğin bilgisayarlara gir. Herkese açık bir sürümde araya bir sunucu (API) konması gerekir.

**Yönetici şifresi unutulursa:** güvenlik nedeniyle programdan sıfırlanamaz. Ortak veritabanının sahibi Supabase'deki SQL Editor'da aşağıdaki komutu çalıştırır, sonra programda Yönetim'e basınca yeni yönetici hesabı açılır. Kurumlar, kullanıcılar ve ilanlar etkilenmez.

```sql
delete from otokarsi.hesaplar where tur = 'yonetici';
```

**Yapay zeka önerisi (isteğe bağlı):** [Google AI Studio](https://aistudio.google.com) üzerinde ücretsiz bir Gemini API anahtarı al ve Yönetim → Yapay zekâ sekmesine yapıştır. Anahtar kaydedilmeden önce denenir ve o da şifreli saklanır. Gemini'ye yalnızca yazılan ihtiyaç, bütçe, şehir ve aday araçların bilgileri gider; kurum adı ve telefonu gitmez.

**Google ile giriş (isteğe bağlı):** [Google Cloud Console](https://console.cloud.google.com) üzerinde bir proje aç, Google Auth Platform bölümünde "Desktop app" türünde bir istemci oluştur. Client ID ve Client secret değerlerini programda Yönetim → Google girişi sekmesine yapıştır; şifreli saklanır, depoya yazılmaz. Proje "Testing" durumundayken yalnızca Test users listesine eklenen hesaplar girebilir. Giriş tarayıcıda yapılır (OAuth 2.0, PKCE), program Google şifresini görmez.

## Teknolojiler

| Alan | Kullanılan |
| --- | --- |
| Dil ve platform | C#, .NET 11, Windows Forms |
| Arayüz | DevExpress WinForms 26.2 (GridControl, TileView, LayoutControl, ChartControl, MapControl); ana sayfa, marka ve harita sayfalarında WPF |
| Giriş | Google OAuth 2.0 (PKCE), PBKDF2 şifre özeti |
| Yapay zeka | Google Gemini API (HttpClient ile, JSON şemalı cevap) |
| Veritabanı | Entity Framework Core 11; ortak kayıtlar PostgreSQL (Supabase), yerel kayıtlar ve ayarlar SQLite |

## Yapı

| Proje | Görevi |
| --- | --- |
| `OtoKarsi` | Pencereler ve DevExpress ekranları |
| `OtoKarsi.Vitrin` | Üst menü, ana sayfa, marka ve harita sayfaları |
| `OtoKarsi.Veri` | Araç, hesap, ilan, talep ve mesaj sınıfları, arama ve veritabanı |

Dil: yazılar kodda Türkçedir. `OtoKarsi.Veri/Dil.cs`, `Kaynak/ingilizce.tsv` sözlüğüyle ekranda gösterilen yazıyı çevirir; veritabanındaki değerler değişmez.

## Veritabanı

```mermaid
erDiagram
    markalar ||--o{ araclar : "modelleri"
    araclar ||--o{ arac_yakitlari : ""
    yakitlar ||--o{ arac_yakitlari : ""
    araclar ||--o{ ilanlar : "modeli"
    hesaplar ||--o{ ilanlar : "kurumun ilanları"
    ilanlar ||--o| ilan_fotograflari : ""
    ilanlar |o--o{ talepler : "kiralama"
    hesaplar ||--o{ talepler : "kullanıcı ve kurum"
    talepler ||--o| degerlendirmeler : "puan ve yorum"
    hesaplar ||--o{ favoriler : ""
    ilanlar ||--o{ favoriler : ""
    hesaplar ||--o{ mesajlar : "kullanıcı ve kurum"
    hesaplar {
        string tur "kullanici, kurum, yonetici"
    }
    ayarlar {
        string anahtar
        string deger
    }
```

Şifreler açık yazılmaz, tuzlanmış özetleri (PBKDF2) saklanır.

## Veriler ve görseller

- Katalogdaki araç değerleri ve teknik bilgiler **örnektir**.
- Araç fotoğrafları Wikimedia Commons'tandır. Her fotoğrafın sahibi ve lisansı kartında yazar.
- Hava durumu ve iklim verisi [Open-Meteo.com](https://open-meteo.com) servisinden gelir (CC BY 4.0). Yalnızca seçilen ilin koordinatı gönderilir.
- Şehir fotoğrafları Unsplash, videolar Pexels'tendir.
- Rent a car haritası ve kiralama yerleri © [OpenStreetMap](https://www.openstreetmap.org/copyright) katkıda bulunanlar (ODbL). Yer listesi bilgisayarda saklanır, haftada bir yenilenir. Bu servislere kullanıcı bilgisi gönderilmez.
- Türkiye haritasındaki il sınırları [Turkey-Maps-GeoJSON](https://github.com/alpers/Turkey-Maps-GeoJSON) projesindendir (Apache 2.0), basitleştirilmiştir. Yerlerin fotoğrafları Wikimedia Commons'tandır, [tam liste ve lisanslar](docs/harita-fotograflari.md) ayrı dosyadadır.
- Marka adları ve logolar sahiplerine aittir. Bu proje markalarla bağlantılı değildir.

Geliştirirken Claude Code yapay zeka aracından yararlanıldı.
