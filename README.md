# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. MVC ana sayfası ve örnek hasta görünümünün ardından, hayvan sahibi ve evcil hayvan kayıtları için SQLite veritabanı altyapısını hazırladım.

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

Örnek sayfadaki kayıtlar hâlâ her istekte yeniden hazırlanır ve veritabanından okunmaz. Kalıcı kayıt altyapısı hazırdır; uygulamada veri ekleme, düzenleme veya silme ekranları henüz yoktur. Yerel veritabanına gerçek hasta veya hayvan sahibi kaydı eklenmedi.

Planlananlar:

- Hayvan sahibi, hasta ve muayene kayıtlarının yönetimi.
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

Global EF aracının sürümü değiştirilmedi. Yerel sürüm `dotnet tool run dotnet-ef --version` ile kontrol edilebilir; gerekirse EF komutları `dotnet tool run dotnet-ef -- migrations list --project Vetsystem.csproj` biçiminde açıkça yerel araçla çalıştırılabilir.

## MVC örneği

`/Klinik/Ornek` isteği, varsayılan rota üzerinden `KlinikController` içindeki `Ornek` action'ına ulaşır. Action bir `KlinikOrnekViewModel` oluşturur ve `return View(model)` ile `Views/Klinik/Ornek.cshtml` dosyasına gönderir. Razor, listedeki kayıtları HTML tabloya dönüştürür. Bu sayfa bir REST API uç noktası değil, HTML döndüren bir MVC sayfasıdır.

## Veritabanı modeli

Entity sınıfları `Models/Entities`, context ve migration dosyaları `Data` klasöründedir. Mevcut ViewModel sınıfları yalnızca ekrana veri taşımaya devam eder.

| Tablo | Alanlar |
| --- | --- |
| HayvanSahipleri | Id (PK), Ad, Soyad, Telefon, Eposta |
| EvcilHayvanlar | Id (PK), Ad, Tur, Irk, DogumTarihi, Kilo, HayvanSahibiId (FK) |

```mermaid
erDiagram
    HayvanSahipleri ||--o{ EvcilHayvanlar : "sahiptir"
```

Bir sahibin sıfır veya daha fazla evcil hayvanı olabilir. Her evcil hayvanın bir sahibi olmalıdır. `EvcilHayvanlar.HayvanSahibiId`, `HayvanSahipleri.Id` alanına bağlanır ve indekslidir. `Restrict` nedeniyle hayvanı bulunan bir sahip doğrudan silinemez; hayvan kayıtları kendiliğinden silinmez.

Ad, soyad, telefon ve hayvan türü zorunludur. E-posta, ırk ve doğum tarihi bilinmiyorsa boş bırakılabilir. Ad/soyad ve ırk en fazla 80, tür 50, telefon 20, e-posta 254 karakterdir. Doğum tarihi gelecekte olamaz. Kilo 0,01–1000 kg aralığındadır ve SQLite `REAL` türünde tutulur; doğum tarihi C# tarafında `DateOnly?`, SQLite tarafında `TEXT` türündedir.

Data Annotations ve `IValidatableObject`, uygulama doğrulaması içindir; EF Core `SaveChanges` bunları kendiliğinden çalıştırmaz. Gelecek kayıt ekranlarında sunucu tarafında doğrulama yapılacak. SQLite'ta uzunluk bilgisi tek başına karakter sınırını zorlamaz. Veritabanı tarafında PK, FK, zorunlu sütunlar ve kilo için ayrıca `CHECK` kuralı bulunur.

### Gelecekte Identity bağlantısı

Hayvan sahibi, klinikte takip edilen kişiyi temsil eder; giriş hesabı değildir. Bu aşamada Identity paketi veya kullanıcı tablosu eklenmedi. Identity aşamasında `ApplicationDbContext`, `IdentityDbContext<ApplicationUser>` tabanına geçirilebilir. Sahibin mevcut sayısal `Id` alanı korunarak, kullanıcı hesabına isteğe bağlı ve benzersiz bir `ApplicationUserId` dış anahtarı eklenmesi planlanıyor. Böylece hesabı olmayan bir sahip kayıtlı kalabilir; her personelin hayvan sahibi profili olması gerekmez. Hesap silindiğinde klinik kayıtlarının korunması ayrıca yapılandırılacak.

## Ekran görüntüleri

Ana sayfa ve örnek hasta sayfası çalışıyor. Henüz ekran görüntüsü eklenmedi; uygulamadan alınan gerçek görüntüler daha sonra bu bölüme eklenecek.

## REST API

Henüz REST API geliştirilmedi. API hazır olduğunda HTTP metotları, adresler, yetki gereksinimleri, istek ve yanıt örnekleri ile durum kodları burada yer alacak.

## MCP

Henüz MCP sunucusu oluşturulmadı. Sunucu geliştirildiğinde araçların görevleri, girdileri, çıktıları ve bağlantı adımları burada açıklanacak.

## Kontroller

- `dotnet restore` ve `dotnet build` başarılı; build sonucu 0 hata, 0 uyarı.
- `/`, `/Home/Index` ve `/Klinik/Ornek` istekleri HTTP 200 döndürüyor.
- Ana sayfadaki bağlantılar ve yerel CSS, JavaScript, SVG dosyaları HTTP üzerinden kontrol edildi.
- Tanımlanmayan bir sayfa adresi HTTP 404 döndürüyor.
- `tests/Vetsystem.Tests` projesindeki 6 xUnit testi başarılı. Testler gerçek SQLite sağlayıcısını bellek içinde kullanır; yerel veritabanını açmaz veya silmez.
- Testler migration, kayıtların yeniden okunması, LINQ ile bire-çok ilişki, geçersiz FK, silme kısıtı, kilo kısıtı ve alan doğrulamasını kapsar.
- İlk migration uygulandı; bekleyen migration veya model değişikliği yok. Gerçek veritabanında tablo, FK ve bütünlük kontrolleri başarılı.

Testleri çalıştırmak için:

```sh
dotnet restore tests/Vetsystem.Tests/Vetsystem.Tests.csproj
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
```

## Sonraki adım

Hayvan sahibi ve evcil hayvan ekleme/listeleme ekranlarını, sunucu doğrulaması ve veritabanı bağlantısıyla geliştirmek.
