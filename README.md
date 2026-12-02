# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. Hayvan sahibi ve evcil hayvan CRUD işlemlerinin yanında klinik bilgileri, haftalık çalışma saatleri ve hizmetler de SQLite üzerinde yönetilebiliyor. Randevu ve muayene modülleri henüz geliştirilmedi.

## Geliştirme durumu

Tamamlananlar:

- Kök dizinde ASP.NET Core MVC uygulaması oluşturuldu.
- Bootstrap 5 ile Türkçe ve farklı ekran boyutlarına uyarlanan ana sayfa hazırlandı.
- Hizmetler, veterinerler ve randevular için planlanan modüller tanıtıldı.
- Controller'dan ViewModel aracılığıyla Razor View'a veri aktarımı uygulandı.
- `/Klinik/Ornek` sayfasında Mavi, Zeytin ve Pati adlı üç örnek hasta gösteriliyor.
- EF Core ile hayvan sahibi ve evcil hayvan entity sınıfları ve bire-çok ilişkisi oluşturuldu.
- `ApplicationDbContext`, alan doğrulamaları ve ilk migration hazırlandı.
- SQLite veritabanı migration ile oluşturuldu; veritabanı ve ilişki kontrolleri otomatik testlerle doğrulandı.
- Hayvan sahibi ve evcil hayvan için liste, detay, ekleme, düzenleme ve silme onayı ekranları hazırlandı.
- Sahip listesi ad, soyad veya telefonla; hayvan listesi ad, tür veya sahip adıyla filtrelenebiliyor.
- Hayvan formunda veritabanındaki sahipler seçiliyor. Hayvanı bulunan sahibin silinmesi engelleniyor; hayvan başka bir sahibe aktarılabiliyor.
- Formlarda input ViewModel, istemci/sunucu doğrulaması, antiforgery ve başarılı işlemden sonra yönlendirme kullanılıyor.
- Veri işlemleri, ileride API ve MCP tarafından da kullanılabilecek `IKlinikKayitService` / `KlinikKayitService` katmanına taşındı.
- Tek kliniğin iletişim bilgileri ve haftanın yedi günü için çalışma saatleri görüntülenip düzenlenebiliyor.
- Hizmetler eklenebiliyor, listelenebiliyor, adla aranabiliyor, düzenlenebiliyor ve onayla silinebiliyor. Aktif/pasif durumu form üzerinden değiştiriliyor.
- Klinik ve hizmet kuralları ortak `IKlinikYonetimService` / `KlinikYonetimService` katmanında uygulanıyor.

`/Klinik/Ornek` sayfasındaki kayıtlar hâlâ her istekte yeniden hazırlanır ve veritabanından okunmaz. Gerçek veritabanı ekranları `/HayvanSahipleri` ve `/EvcilHayvanlar` adreslerindedir. Denemelerde yalnızca kurgusal kayıtlar kullanıldı.

Kullanıcı girişi ve roller henüz yoktur. CRUD Controller'ları ortak bir filtreyle yalnızca `Development` ortamında açılır; diğer ortamlarda geçerli CRUD rotaları HTTP 404 döndürür. Bu bir kullanıcı yetkilendirme sistemi değildir. Şimdilik uygulama yalnızca yerel geliştirme ve test için kullanılmalıdır.

Planlananlar:

- Aşı ve muayene geçmişi.
- Randevu oluşturma, güncelleme, iptal etme ve çakışma kontrolü.
- Veteriner bilgileri ve çalışma takvimi.
- Kullanıcı girişi ve rollere göre yetkilendirme.
- REST API ve MCP sunucusu.

## Teknolojiler

Şu anda .NET 10, ASP.NET Core MVC, C#, Razor, Bootstrap 5.3.3, SQLite ve Entity Framework Core 10.0.15 kullanılıyor. Bootstrap dosyaları proje içinde bulunuyor; sayfalar için CDN bağlantısı gerekmiyor. Sürüm takibi Git ile yapılıyor. `global.json`, SDK 10.0.404 sürümünü veya aynı özellik bandındaki uygun daha yeni bir yamayı seçiyor.

Veritabanı paketleri `Microsoft.EntityFrameworkCore.Sqlite` ve `Microsoft.EntityFrameworkCore.Design` 10.0.15 sürümündedir. Migration aracı `dotnet-ef` 10.0.15, kökteki `dotnet-tools.json` ile projeye özeldir. ASP.NET Core Identity henüz eklenmedi.

## Kurulum ve çalıştırma

.NET 10 SDK gereklidir. `Vetsystem.csproj` dosyasının bulunduğu kök klasörde:

```sh
dotnet tool restore
dotnet restore Vetsystem.csproj
dotnet build Vetsystem.csproj --no-restore
dotnet ef database update --project Vetsystem.csproj
dotnet run --project Vetsystem.csproj --launch-profile http
```

Ana sayfa: http://localhost:5080

Örnek hasta sayfası: http://localhost:5080/Klinik/Ornek

Hayvan sahipleri: http://localhost:5080/HayvanSahipleri

Evcil hayvanlar: http://localhost:5080/EvcilHayvanlar

Klinik bilgileri: http://localhost:5080/KlinikYonetimi

Hizmetler: http://localhost:5080/Hizmetler

Klinik ekranında önce ad, telefon ve adres kaydedilir. İlk kayıt, haftanın yedi gününü kapalı olarak hazırlar; çalışma saatleri bu ekrandaki bağlantıyla düzenlenir. Ardından hizmet eklenebilir. Klinik veya örnek hizmetler uygulama açılışında otomatik oluşturulmaz. Menüdeki Yönetim bölümünden bu ekranlara ulaşılır; hepsi yalnızca Development ortamında açıktır.

CRUD denemesinde önce bir sahip, ardından bu sahibe bağlı bir hayvan oluşturulur. Her iki bölümde de liste üzerindeki bağlantılardan detay, düzenleme ve silme onayı ekranlarına ulaşılır. GET isteği kayıt silmez; silme ancak onay formunun POST isteğiyle yapılır.

Uygulamayı durdurmak için terminalde `Ctrl+C` kullanılır. `http` profili geliştirme ortamında çalışır. Farklı port gerekirse son komuta `--urls http://localhost:5081` eklenebilir.

macOS'ta SDK kullanıcı dizinindeki `.dotnet` klasörüne kuruluysa, aynı terminalde önce şu ayarlar yapılabilir:

```sh
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
```

Bu bilgisayarda SDK 10.0.404 ve .NET 10 çalışma zamanı bu kullanıcı kurulumunda doğrulandı.

### Migration işlemleri

İlk migration aşağıdaki komutla oluşturuldu ve kaynak kodu projeye eklendi. Depoyu indirdikten sonra bu migration'ı yeniden oluşturmak gerekmez; `database update` komutu yeterlidir.

```sh
dotnet ef migrations add InitialCreate --project Vetsystem.csproj --output-dir Data/Migrations
dotnet ef migrations list --project Vetsystem.csproj
dotnet ef database update --project Vetsystem.csproj
dotnet ef migrations has-pending-model-changes --project Vetsystem.csproj
```

`migrations add`, model değişikliğini C# kaynak dosyalarına dönüştürür. `database update`, bu dosyalardaki uygulanmamış değişiklikleri veritabanına işler. Uygulama başlangıcında otomatik migration çalıştırılmaz. Komutlar proje kökünden çalıştırılır; bağlantı `appsettings.json` içindeki `DefaultConnection` ayarından okunur. `vetsystem.db` yerel olarak oluşur, depoya eklenmez. Migration kaynakları ise paylaşılır.

Hayvan sahibi/hayvan CRUD aşamasında şema değişmemişti. Klinik ve hizmet aşamasında `AddClinicAndServices` migration'ı eklendi. `database update` artık mevcut `InitialCreate` sonrasında bu migration'ı da uygular; eski tablolar ve kayıtlar korunur.

Global EF aracının sürümü değiştirilmedi. Yerel sürüm `dotnet tool run dotnet-ef --version` ile kontrol edilebilir; gerekirse EF komutları `dotnet tool run dotnet-ef -- migrations list --project Vetsystem.csproj` biçiminde açıkça yerel araçla çalıştırılabilir.

## MVC örneği

`/Klinik/Ornek` isteği, varsayılan rota üzerinden `KlinikController` içindeki `Ornek` action'ına ulaşır. Action bir `KlinikOrnekViewModel` oluşturur ve `return View(model)` ile `Views/Klinik/Ornek.cshtml` dosyasına gönderir. Razor, listedeki kayıtları HTML tabloya dönüştürür. Bu sayfa bir REST API uç noktası değil, HTML döndüren bir MVC sayfasıdır.

## Veritabanı modeli

Entity sınıfları `Models/Entities`, context ve migration dosyaları `Data` klasöründedir. Mevcut ViewModel sınıfları yalnızca ekrana veri taşımaya devam eder.

| Tablo | Alanlar |
| --- | --- |
| HayvanSahipleri | Id (PK), Ad, Soyad, Telefon, Eposta |
| EvcilHayvanlar | Id (PK), Ad, Tur, Irk, DogumTarihi, Kilo, HayvanSahibiId (FK) |
| Klinikler | Id (PK), Ad, Telefon, Eposta, Adres, Aciklama |
| KlinikCalismaSaatleri | Id (PK), KlinikId (FK), Gun, AcilisSaati, KapanisSaati, Kapali |
| Hizmetler | Id (PK), KlinikId (FK), Ad, Aciklama, SureDakika, UcretKurus, Aktif |

```mermaid
erDiagram
    HayvanSahipleri ||--o{ EvcilHayvanlar : "sahiptir"
    Klinikler ||--o{ KlinikCalismaSaatleri : "calisma plani"
    Klinikler ||--o{ Hizmetler : "sunar"
```

Bir sahibin sıfır veya daha fazla evcil hayvanı olabilir. Her evcil hayvanın bir sahibi olmalıdır. `EvcilHayvanlar.HayvanSahibiId`, `HayvanSahipleri.Id` alanına bağlanır ve indekslidir. `Restrict` nedeniyle hayvanı bulunan bir sahip doğrudan silinemez; hayvan kayıtları kendiliğinden silinmez.

Ad, soyad, telefon ve hayvan türü zorunludur. E-posta, ırk ve doğum tarihi bilinmiyorsa boş bırakılabilir. Ad/soyad ve ırk en fazla 80, tür 50, telefon 20, e-posta 254 karakterdir. Doğum tarihi gelecekte olamaz. Kilo 0,01–1000 kg aralığındadır ve SQLite `REAL` türünde tutulur; doğum tarihi C# tarafında `DateOnly?`, SQLite tarafında `TEXT` türündedir.

Data Annotations ve `IValidatableObject`, uygulama doğrulaması içindir; EF Core `SaveChanges` bunları kendiliğinden çalıştırmaz. Form ViewModel'leri MVC tarafından doğrulanır; servis katmanı da kendisine gelen girdileri kayıttan önce doğrular. Böylece gelecekte MVC dışından çağrıldığında da iş kuralları korunur. SQLite'ta uzunluk bilgisi tek başına karakter sınırını zorlamaz. Veritabanı tarafında PK, FK, zorunlu sütunlar ve kilo için ayrıca `CHECK` kuralı bulunur.

### Klinik, çalışma saatleri ve hizmetler

Bu sürümde tek klinik yönetilir. İlk kayıt ve sonraki düzenlemeler aynı klinik üzerinde yapılır. İlişkilerde `KlinikId` kullanıldığı için veri modeli ileride çoklu kliniğe genişletilebilir; çoklu klinik seçim/yönetim ekranı henüz yoktur.

Her klinik için gün tekildir: `(KlinikId, Gun)` üzerinde benzersiz indeks vardır. Form haftanın yedi gününü birer kez ister. Kapalı günün saatleri boş saklanır. Açık günün açılış ve kapanış saati zorunludur; kapanış açılıştan sonra olmalıdır. Saatler dakika hassasiyetindedir; gece yarısını aşan vardiya yoktur. İlişki, gün ve saat kuralları SQLite kısıtlarıyla da desteklenir.

Hizmet süresi 1–1440 dakika, ücret 0–1.000.000 TL aralığındadır. Ücret en fazla iki ondalık basamak içerebilir. C# tarafında `decimal` kullanılır; EF Core değer dönüşümüyle SQLite'ta `UcretKurus` adlı `INTEGER` sütununda saklanır. Örneğin 1250,75 TL, veritabanında 125075 kuruştur. Böylece para için `double` kullanılmaz. Dönüşümün tamlığı SQLite testleriyle doğrulandı. Bu alanlar için istemci ve sunucu doğrulaması bulunur.

Her hizmet bir kliniğe bağlıdır. Klinik ilişkileri `Restrict` kullanır; bağlı hizmetler ve çalışma saatleri kendiliğinden silinmez. Klinik silme ekranı yoktur. Pasif hizmetler yönetim listesinde kalır; henüz randevuya hizmet seçme işlemi geliştirilmedi.

## CRUD istek akışı

Controller form verisini entity yerine input ViewModel olarak alır ve `ModelState` sonucunu kontrol eder. Servis, kaydı veya seçilen sahibi bulur, kuralları denetler ve izin verilen alanları entity'ye aktarır. `ApplicationDbContext.SaveChangesAsync` değişikliği SQLite'a yazar. Başarılı POST, detay veya liste sayfasına yönlendirilir; doğrulama hatasında form ve Türkçe hata mesajları tekrar gösterilir. Bulunamayan kayıtlar HTTP 404 döndürür.

Liste sorguları LINQ ile hazırlanıp EF Core tarafından SQL'e çevrilir. Okuma sorgularında `AsNoTracking`, ilişkili kayıtları getirmek için `Include` kullanılır. Veritabanı çağrıları `async/await` ile beklenir. Formlarda istemci doğrulaması için proje içindeki jQuery Validation dosyaları da kullanılır; sunucu doğrulaması her durumda uygulanır.

### Gelecekte Identity bağlantısı

Hayvan sahibi, klinikte takip edilen kişiyi temsil eder; giriş hesabı değildir. Bu aşamada Identity paketi veya kullanıcı tablosu eklenmedi. Identity aşamasında `ApplicationDbContext`, `IdentityDbContext<ApplicationUser>` tabanına geçirilebilir. Sahibin mevcut sayısal `Id` alanı korunarak, kullanıcı hesabına isteğe bağlı ve benzersiz bir `ApplicationUserId` dış anahtarı eklenmesi planlanıyor. Böylece hesabı olmayan bir sahip kayıtlı kalabilir; her personelin hayvan sahibi profili olması gerekmez. Hesap silindiğinde klinik kayıtlarının korunması ayrıca yapılandırılacak.

## Ekran görüntüleri

Ana sayfa, örnek hasta sayfası ve CRUD ekranları çalışıyor. Henüz ekran görüntüsü eklenmedi; uygulamadan alınan gerçek görüntüler daha sonra bu bölüme eklenecek.

## REST API

Henüz REST API geliştirilmedi. API hazır olduğunda HTTP metotları, adresler, yetki gereksinimleri, istek ve yanıt örnekleri ile durum kodları burada yer alacak.

## MCP

Henüz MCP sunucusu oluşturulmadı. Sunucu geliştirildiğinde araçların görevleri, girdileri, çıktıları ve bağlantı adımları burada açıklanacak.

## Kontroller

- `dotnet restore` ve `dotnet build` başarılı; build sonucu 0 hata, 0 uyarı.
- `/`, `/Home/Index` ve `/Klinik/Ornek` istekleri HTTP 200 döndürüyor.
- Ana sayfadaki bağlantılar ve yerel CSS, JavaScript, SVG dosyaları HTTP üzerinden kontrol edildi.
- Tanımlanmayan bir sayfa adresi HTTP 404 döndürüyor.
- `tests/Vetsystem.Tests` projesindeki 73 xUnit testi başarılı. Önceki 35 testin senaryoları korundu; migration testi artık mevcut migration'ların tamamının uygulanmasını kontrol eder. Veritabanı testleri gerçek SQLite sağlayıcısını bellek içinde kullanır; yerel veritabanını açmaz veya silmez.
- Testler migration, sahip/hayvan CRUD, sahip değiştirme, LINQ filtreleri, geçersiz FK, silme kısıtı, gelecekteki doğum tarihi, kilo sınırları ve alan doğrulamasını kapsar. Ortam filtresi ve POST action'larının antiforgery koruması ayrıca test edilir.
- Ayrı bir deneme veritabanında 80 Development HTTP kontrolü geçti: ekranlar, gerçek POST işlemleri, hatalı girdiler, 404, antiforgery, izin verilmeyen ek form alanları ve yönlendirmeler doğrulandı.
- Klinik/hizmet ekranları için ayrıca 55 HTTP kontrolü geçti: ilk klinik, saat hataları, hizmet CRUD, ücret hassasiyeti, arama ve aktif/pasif durumları denetlendi.
- Yerel HTTPS üzerinden 31 Production kontrolü geçti. Önceki ve yeni yönetim action'ları HTTP 404, ana sayfa ve örnek sayfa 200 döndürüyor. Bu kontroller public sunucuya dağıtım içermez.
- İki migration uygulandı; bekleyen migration veya model değişikliği yok. Gerçek veritabanında tablo, FK ve bütünlük kontrolleri başarılı. Eski migration'dan yükseltme testi, önceden eklenmiş sahip ve hayvanın korunduğunu doğruluyor.

Testleri çalıştırmak için:

```sh
dotnet restore tests/Vetsystem.Tests/Vetsystem.Tests.csproj
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
```

## Sonraki adım

Veteriner profilleri, uzmanlık ilişkileri ve müsaitlik yönetimini geliştirmek. Identity ve rol tabanlı erişim ayrı bir sonraki aşamada ele alınacak.
