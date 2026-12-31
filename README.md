<p align="center">
  <img src="docs/logo.png" alt="otokarşı logosu" width="140">
</p>

<h1 align="center">otokarşı</h1>

<p align="center">
  Araçları yan yana koyan, sana uygun kiralık aracı bulan Windows masaüstü programı.<br>
  Nesne Tabanlı Programlama dersi dönem projesi
</p>

<p align="center">
  <a href="#otokarşı-ai">otokarşı AI</a> ·
  <a href="#neler-yapıyor">Özellikler</a> ·
  <a href="#ekran-görüntüleri">Ekran görüntüleri</a> ·
  <a href="#çalıştırma">Çalıştırma</a> ·
  <a href="#yapı">Yapı</a> ·
  <a href="#veritabanı">Veritabanı</a> ·
  <a href="docs/otokarsi-rapor.pdf">Proje raporu (PDF)</a>
</p>

![Ana sayfa](docs/ekranlar/ana-sayfa.jpg)

## otokarşı AI

**İhtiyacını kendi cümlelerinle yaz, otokarşı AI yayındaki ilanlardan sana uyanları nedenleriyle önersin.**

![otokarşı AI araç önerisi](docs/ekranlar/otokarsi-ai.jpg)

- **Günlük dilden anlar:** "debriyajla uğraşmak istemiyorum" yazınca otomatik vites arar.
- **Gerçek ilanlardan seçer:** araç uydurmaz, adayları program veritabanından verir. Uygun ilan yoksa bunu söyleyip katalogdan model önerir.
- **Cevabı denetlenir:** renk, vites, yakıt, yıl, kilometre, koltuk, bagaj ve bütçeyi program kayıtlarla karşılaştırır. Yapay zekânın yazdığı neden kayda uymuyorsa gösterilmez, yerine kayıttaki bilgi yazılır.
- **Bilmediğini söyler:** kayıtlarda tutulmayan bir özellik istenirse ona bakamadığını yazar.
- **Gizlilik:** Google Gemini'ye yalnızca yazılan ihtiyaç, bütçe, şehir ve araç bilgileri gider; kurum adı ve telefonu gitmez.

```mermaid
flowchart LR
    A["Kullanıcının yazısı"] --> B["Gemini: isteği şartlara çevirir"]
    B --> C["Program: ilanları şartlara göre süzer"]
    C --> D["Gemini: en çok 3 aracı seçer, nedenini yazar"]
    D --> E["Program: nedenleri kayıtlarla denetler"]
    E --> F["Öneri"]
```

<sub>Görüntüdeki ilanlar ve yapay zekâ cevabı örnektir; süzme ve denetleme programın kendisidir. Çalışması için ücretsiz bir Gemini anahtarı gerekir, <a href="#çalıştırma">nasıl alınacağı aşağıda</a>.</sub>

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
- **Elektrikli araç şarj yerleri:** aynı haritada Türkiye'deki şarj istasyonları; biliniyorsa soket türü (Type 2, CCS, CHAdeMO), gücü, çalışma saatleri ve yol tarifi
- **otokarşı AI:** bütçe, şehir ve ihtiyaca göre Google Gemini ile araç önerisi ([ayrıntısı yukarıda](#otokarşı-ai))
- **Yönetim:** yönetici için araç ekleme, düzenleme, silme, kurum başvuruları, veritabanı ve yapay zeka ayarları
- **Ortak veritabanı:** hesaplar ve ilanlar internetteki PostgreSQL veritabanında tutulabilir; internet yoksa program bilgisayardaki kayıtlarla açılır
- Türkçe ve İngilizce dil seçeneği (menüdeki TR | EN)
- Gece ve gündüz modu

## Ekran görüntüleri

Görüntülerdeki hesaplar ve ilanlar örnektir.

### Kiralama

| İlanlar ve müsaitlik | İlan ayrıntısı |
| --- | --- |
| ![İlanlar ve müsaitlik](docs/ekranlar/ilanlar.jpg) | ![İlan ayrıntısı](docs/ekranlar/ilan-ayrinti.jpg) |

| Kiralama talebi | Rent a car ile sohbet |
| --- | --- |
| ![Kiralama talebi](docs/ekranlar/kiralama.jpg) | ![Rent a car ile sohbet](docs/ekranlar/sohbet.jpg) |

### Araç bulma ve karşılaştırma

| Katalog ve filtreler | Fotoğraflı araç seçimi |
| --- | --- |
| ![Katalog ve filtreler](docs/ekranlar/katalog.jpg) | ![Fotoğraflı araç seçimi](docs/ekranlar/arac-secme.jpg) |

| Karşılaştırma ve "Bence bu" | Tablo ve grafikler |
| --- | --- |
| ![Karşılaştırma ve "Bence bu"](docs/ekranlar/karsilastirma.jpg) | ![Tablo ve grafikler](docs/ekranlar/karsilastirma-grafik.jpg) |

| Marka sayfası | Hava durumuna göre öneri |
| --- | --- |
| ![Marka sayfası](docs/ekranlar/marka.jpg) | ![Hava durumuna göre öneri](docs/ekranlar/hava-durumu.jpg) |

### Haritalar

| Rent a car haritası | Elektrikli araç şarj yerleri |
| --- | --- |
| ![Rent a car haritası](docs/ekranlar/rent-a-car.jpg) | ![Elektrikli araç şarj yerleri](docs/ekranlar/sarj-yerleri.jpg) |

| Soket, güç ve yol tarifi | Türkiye haritası |
| --- | --- |
| ![Soket, güç ve yol tarifi](docs/ekranlar/sarj-ayrinti.jpg) | ![Türkiye haritası](docs/ekranlar/turkiye.jpg) |

### Hesaplar ve paneller

| Kullanıcı girişi | Kurumsal giriş |
| --- | --- |
| ![Kullanıcı girişi](docs/ekranlar/kullanici-girisi.jpg) | ![Kurumsal giriş](docs/ekranlar/kurumsal-giris.jpg) |

| Müşterinin talepleri | Favoriler |
| --- | --- |
| ![Müşterinin talepleri](docs/ekranlar/hesabim.jpg) | ![Favoriler](docs/ekranlar/favoriler.jpg) |

| Kurumun özeti | Kuruma gelen talepler |
| --- | --- |
| ![Kurumun özeti](docs/ekranlar/kurum-ozeti.jpg) | ![Kuruma gelen talepler](docs/ekranlar/kurum-talepleri.jpg) |

| Yönetim | otokarşı AI soru ekranı |
| --- | --- |
| ![Yönetim](docs/ekranlar/yonetim.jpg) | ![otokarşı AI soru ekranı](docs/ekranlar/otokarsi-ai-soru.jpg) |

### Görünüm

| Gündüz modu | İngilizce |
| --- | --- |
| ![Gündüz modu](docs/ekranlar/ana-sayfa-gunduz.jpg) | ![İngilizce](docs/ekranlar/ingilizce.jpg) |

## Sırada ne var?

- [x] Kurumların ilan verebilmesi
- [x] Yapay zeka ile bütçeye ve ilanlara göre araç önerisi (Google Gemini)
- [x] Şehrin gerçek hava durumuna göre öneri
- [x] Türkiye haritası: önemli yerler ve ile uygun araç tipi
- [x] Haritada araç kiralama yerleri ve elektrikli araç şarj yerleri
- [x] Kiralama talepleri, müsaitlik ve gecikme takibi, favoriler, mesajlar, puan ve yorum
- [x] Google ile giriş
- [x] Türkçe ve İngilizce dil seçeneği
- [x] Fotoğraflı araç seçimi ve rent a car ile sohbet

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

Telefonun 11 hane olması iki yerde denetlenir: kaydetmeden önce C# tarafında, kayıt sırasında veritabanındaki `CHECK` kuralıyla. SQLite kurulmuş tabloya `CHECK` ekleyemediği için eski yerel kayıtlarda aynı işi tetikleyici (trigger) yapar.

## Veriler ve görseller

- Katalogdaki araç değerleri ve teknik bilgiler **örnektir**.
- Araç fotoğrafları Wikimedia Commons'tandır. Her fotoğrafın sahibi ve lisansı kartında yazar.
- Hava durumu ve iklim verisi [Open-Meteo.com](https://open-meteo.com) servisinden gelir (CC BY 4.0). Yalnızca seçilen ilin koordinatı gönderilir.
- Şehir fotoğrafları Unsplash, videolar Pexels'tendir.
- Rent a car haritası, kiralama ve şarj yerleri © [OpenStreetMap](https://www.openstreetmap.org/copyright) katkıda bulunanlar (ODbL). Yer listesi bilgisayarda saklanır, haftada bir yenilenir. Bu servislere kullanıcı bilgisi gönderilmez.
- Türkiye haritasındaki il sınırları [Turkey-Maps-GeoJSON](https://github.com/alpers/Turkey-Maps-GeoJSON) projesindendir (Apache 2.0), basitleştirilmiştir. Yerlerin fotoğrafları Wikimedia Commons'tandır, [tam liste ve lisanslar](docs/harita-fotograflari.md) ayrı dosyadadır.
- Marka adları ve logolar sahiplerine aittir. Bu proje markalarla bağlantılı değildir.

Geliştirirken Claude Code yapay zeka aracından yararlanıldı.
