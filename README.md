# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. Hayvan sahibi ve evcil hayvan kayıtlarının yanında klinik bilgileri, hizmetler, veteriner hekimler, uzmanlıklar ve haftalık çalışma planları SQLite üzerinde yönetilebiliyor. ASP.NET Core Identity ile kayıt, giriş, çıkış, hesap profili ve Admin/Veteriner/Üye yetkilendirmesi eklendi. Gerçek randevu, aşı ve muayene modülleri henüz geliştirilmedi.

## Geliştirme durumu

Tamamlananlar:

- Kök dizinde ASP.NET Core MVC uygulaması oluşturuldu.
- Bootstrap 5 ile Türkçe ve farklı ekran boyutlarına uyarlanan ana sayfa hazırlandı.
- Ana sayfada uygulamanın modülleri tanıtıldı.
- Controller'dan ViewModel aracılığıyla Razor View'a veri aktarımı uygulandı.
- `/Klinik/Ornek` sayfasında Mavi, Zeytin ve Pati adlı üç örnek hasta gösteriliyor.
- EF Core ile hayvan sahibi ve evcil hayvan entity sınıfları ve bire-çok ilişkisi oluşturuldu.
- `ApplicationDbContext`, alan doğrulamaları ve ilk migration hazırlandı.
- SQLite veritabanı migration ile oluşturuldu; veritabanı ve ilişki kontrolleri otomatik testlerle doğrulandı.
- Hayvan sahibi ve evcil hayvan için liste, detay, ekleme, düzenleme ve silme onayı ekranları hazırlandı.
- Sahip listesi ad, soyad veya telefonla; hayvan listesi ad, tür veya sahip adıyla filtrelenebiliyor.
- Hayvan formunda kullanıcının erişebildiği sahipler seçiliyor. Hayvanı bulunan sahibin silinmesi engelleniyor; Admin hayvanı başka bir sahibe aktarabiliyor.
- Formlarda input ViewModel, istemci/sunucu doğrulaması, antiforgery ve başarılı işlemden sonra yönlendirme kullanılıyor.
- Veri işlemleri, ileride API ve MCP tarafından da kullanılabilecek `IKlinikKayitService` / `KlinikKayitService` katmanına taşındı.
- Tek kliniğin iletişim bilgileri ve haftanın yedi günü için çalışma saatleri görüntülenip düzenlenebiliyor.
- Hizmetler eklenebiliyor, listelenebiliyor, adla aranabiliyor, düzenlenebiliyor ve onayla silinebiliyor. Aktif/pasif durumu form üzerinden değiştiriliyor.
- Klinik ve hizmet kuralları ortak `IKlinikYonetimService` / `KlinikYonetimService` katmanında uygulanıyor.
- Veteriner hekimler eklenebiliyor, listelenebiliyor, düzenlenebiliyor ve güvenli silme onayıyla yönetilebiliyor. Aktif/pasif durumu formdan değiştiriliyor; ad, soyad veya uzmanlıkla arama yapılabiliyor.
- Uzmanlık tanımları ayrı tabloda tutuluyor. Bir hekime birden fazla uzmanlık ve kliniğine ait birden fazla hizmet atanabiliyor; atamalar kaldırılabiliyor.
- Hekimler için aynı gün içinde birden fazla haftalık saat aralığı tanımlanabiliyor. Çakışma, kapalı gün ve klinik saatlerinin dışına çıkma engelleniyor.
- Klinik saatleri, kayıtlı hekim planlarıyla çelişecek şekilde daraltılamıyor veya kapatılamıyor.
- Hekim, atama ve müsaitlik kuralları `IVeterinerYonetimService` / `VeterinerYonetimService` içinde uygulanıyor. İleride kullanılmak üzere hizmet sunan aktif hekimleri ve günlük planı getiren metotlar hazır; gerçek boş randevu saati hesaplanmıyor.
- Identity kullanıcı/rol tabloları ve isteğe bağlı hesap-profil bağlantıları mevcut kayıtların sayısal kimlikleri korunarak eklendi.
- Yeni kayıt yalnız Üye rolü atıyor. Kullanıcı, rol veya hesap bağlantısını forma ek alan göndererek seçemiyor; yeni sahip profili sunucunun belirlediği kullanıcıya bağlanıyor.
- Giriş, POST ile çıkış, hesap profili ve erişim engellendi ekranları hazırlandı. Menü ve işlem bağlantıları kullanıcının rolüne göre gösteriliyor.
- Controller yetkilerinin yanında ortak servis arayüzleri de rol ve kayıt sahipliği denetimi yapıyor. Üye yalnız kendi sahip profiline ve hayvanlarına; Veteriner yalnız kendi hekim profiline ve haftalık planına erişebiliyor.
- Admin için kullanıcı listesi, rol değiştirme ve mevcut sahip/hekim kaydını hesaba bağlama ekranları eklendi. Başka hesaba bağlı profil doğrudan alınamıyor; kendi Admin yetkisini ve son Admin yetkisini kaldırma engelleniyor.

`/Klinik/Ornek` sayfasındaki kayıtlar hâlâ her istekte yeniden hazırlanır ve veritabanından okunmaz. Gerçek kayıtlar hayvan sahibi, hayvan, klinik, hizmet ve hekim yönetimi ekranlarında veritabanından okunur. Denemelerde yalnızca kurgusal kayıtlar kullanıldı; örnek hekim veya uzmanlıklar otomatik eklenmez.

Yönetim ekranları `Production` dahil kimlik ve yetki kontrolüyle çalışır. Ana sayfa, örnek hasta sayfası, kayıt/giriş ve statik dosyalar herkese açıktır; diğer işlemler giriş gerektirir. Yetkisiz rol, erişim engellendi ekranına yönlendirilir. Kullanıcının rolü o bölüme girebildiği halde istenen kayıt kendisine ait değilse HTTP 404 döner. Menüde bir bağlantının gizlenmesi tek güvenlik kontrolü değildir.

Planlananlar:

- Aşı ve muayene geçmişi.
- Randevu oluşturma, güncelleme, iptal etme ve çakışma kontrolü.
- REST API ve MCP sunucusu.

## Teknolojiler

Şu anda .NET 10, ASP.NET Core MVC, C#, Razor, Bootstrap 5.3.3, SQLite ve Entity Framework Core 10.0.15 kullanılıyor. Bootstrap dosyaları proje içinde bulunuyor; sayfalar için CDN bağlantısı gerekmiyor. Sürüm takibi Git ile yapılıyor. `global.json`, SDK 10.0.404 sürümünü veya aynı özellik bandındaki uygun daha yeni bir yamayı seçiyor.

Veritabanı paketleri `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` ve `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 sürümündedir. Migration aracı `dotnet-ef` 10.0.15, kökteki `dotnet-tools.json` ile projeye özeldir. Otomatik testlerde xUnit ve gerçek cookie akışını çalıştıran `Microsoft.AspNetCore.Mvc.Testing` kullanılır.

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

Veteriner hekimler: http://localhost:5080/Veterinerler

Uzmanlık tanımları: http://localhost:5080/Uzmanliklar

Kayıt: http://localhost:5080/Hesap/Kayit

Giriş: http://localhost:5080/Hesap/Giris

Hesap profili: http://localhost:5080/Hesap/Profil

Admin kullanıcı yönetimi: http://localhost:5080/KullaniciYonetimi

Yeni kullanıcı kayıt ekranından Üye hesabı açabilir; hesapla birlikte kendisine bağlı yeni bir sahip profili oluşur. İlk klinik, hizmet, hekim, uzmanlık ve kullanıcı yetkileri Admin tarafından yönetilir. Klinik ekranında önce ad, telefon ve adres kaydedilir. İlk klinik kaydı haftanın yedi gününü kapalı olarak hazırlar; çalışma saatleri bu ekrandaki bağlantıyla düzenlenir. Hekim detayındaki “Uzmanlık ve hizmetler” bölümünden Admin atama yapar; “Haftalık plan” bölümünden Admin veya ilgili hekim saat yönetimi yapar. Klinik ve örnek klinik kayıtları uygulama açılışında otomatik oluşturulmaz.

Hekim yönetiminde kullanılan adres biçimleri:

| Adres | Açıklama |
| --- | --- |
| `/Veterinerler/Create` | Admin: yeni hekim formu |
| `/Veterinerler/Details/{id}` | Admin veya kendi kaydı için Veteriner; id hekim kaydına aittir |
| `/Veterinerler/Edit/{id}` | Admin veya kendi bilgileri için Veteriner; aktiflik yalnız Admin |
| `/Veterinerler/Delete/{id}` | Admin: hekim silme onayı |
| `/Veterinerler/Atamalar/{id}` | Admin: hekimin uzmanlık ve hizmet atamaları |
| `/Uzmanliklar/Create` | Admin: yeni uzmanlık formu |
| `/Uzmanliklar/Details/{id}` | Admin: uzmanlık detayı; id uzmanlık kaydına aittir |
| `/Uzmanliklar/Edit/{id}` | Admin: uzmanlığı düzenleme |
| `/Uzmanliklar/Delete/{id}` | Admin: uzmanlık silme onayı |
| `/Musaitlikler/Index/{id}` | Admin veya kendi planı için Veteriner; id hekim kaydına aittir |
| `/Musaitlikler/Create/{id}` | Admin veya ilgili Veteriner: yeni aralık; id hekim kaydına aittir |
| `/Musaitlikler/Edit/{id}` | Admin veya ilgili Veteriner: aralık düzenleme; id müsaitlik kaydına aittir |
| `/Musaitlikler/Delete/{id}` | Admin veya ilgili Veteriner: silme onayı; id müsaitlik kaydına aittir |

`{id}` bir yer tutucudur; mevcut kaydın bağlantısından seçilir. Olmayan bir kayıt HTTP 404 döndürür. Saat aralığı düzenlenirken başka bir hekime taşınmaz.

CRUD denemesinde Üye kendi sahip profilini açıp bu profile bağlı bir hayvan oluşturabilir; Admin tüm sahip ve hayvan kayıtlarını yönetebilir. Liste üzerindeki bağlantılardan detay, düzenleme ve silme onayı ekranlarına ulaşılır. GET isteği kayıt silmez; silme ancak antiforgery korumalı onay formunun POST isteğiyle yapılır.

Uygulamayı durdurmak için terminalde `Ctrl+C` kullanılır. `http` profili geliştirme ortamında çalışır. Farklı port gerekirse son komuta `--urls http://localhost:5081` eklenebilir.

macOS'ta SDK kullanıcı dizinindeki `.dotnet` klasörüne kuruluysa, aynı terminalde önce şu ayarlar yapılabilir:

```sh
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
```

Bu bilgisayarda SDK 10.0.404 ve .NET 10 çalışma zamanı bu kullanıcı kurulumunda doğrulandı.

### Yerel gizli ayarlar ve ilk Admin

Uygulama başlangıcında Admin, Veteriner ve Üye rolleri hazırlanır. Herkese açık kayıt ekranı Admin hesabı oluşturmaz. Yerel deneme için ayrı bir demo Admin başlangıcı vardır; yalnız `Development` ortamında `DemoAdmin:Enabled` açık olduğunda çalışır. Kullanıcı adı ve parola `DemoAdmin:StudentNumber` ile `DemoAdmin:Password` ayarlarından alınır. Bu değerler kaynak dosyalara yazılmaz.

Projenin User Secrets kimliği hazırdır. Aşağıdaki komut yalnız sahte değerlerle JSON'u standart girdiden aktarma biçimini gösterir; demo hesabını etkinleştirmez:

```sh
dotnet user-secrets set --project Vetsystem.csproj <<'JSON'
{
  "DemoAdmin:Enabled": false,
  "DemoAdmin:StudentNumber": "SAHTE_KULLANICI_ADI_YER_TUTUCU",
  "DemoAdmin:Password": "SAHTE_PAROLA_YER_TUTUCU"
}
JSON
```

Gerçek parolayı komut argümanına veya bu örnek bloğa yazarak terminal geçmişine kaydetmeyin; gerçek JSON'u güvenli yerel bir kaynaktan standart girdiye aktarın. User Secrets proje dışında saklanır, şifreleme sağlamaz. Yayında ortam değişkenleri veya uygun bir secret store kullanılır. `.env` dosyası uygulama tarafından kendiliğinden okunmaz.

Demo hesabı yalnız Development ve loopback bağlantısı üzerinden `localhost`/loopback host ile giriş yapabilir. Production'da demo hesabının girişi ve önceden alınmış demo cookie'si reddedilir; genel parola kuralları değişmez. Normal bir Üye hesabı yerel demo Admin tarafından kullanıcı yönetiminde Admin yapılabilir; Production için normal bir yönetici hesabı kullanılmalıdır. Demo hesabının rolü ve profil bağları yönetim ekranından değiştirilemez.

### Migration işlemleri

Migration kaynakları sırasıyla `InitialCreate`, `AddClinicAndServices`, `AddVeterinarianManagement` ve `AddIdentityAndAccountLinks` adlarıyla oluşturuldu. Depoyu indirdikten sonra bunları yeniden oluşturmak gerekmez; `database update` komutu yeterlidir. Model geliştirilirken yeni migration oluşturma ve durum kontrolü komutları şöyledir:

```sh
dotnet ef migrations add AddIdentityAndAccountLinks --project Vetsystem.csproj --output-dir Data/Migrations
dotnet ef migrations list --project Vetsystem.csproj
dotnet ef database update --project Vetsystem.csproj
dotnet ef migrations has-pending-model-changes --project Vetsystem.csproj
```

`migrations add`, model değişikliğini C# kaynak dosyalarına dönüştürür. `database update`, bu dosyalardaki uygulanmamış değişiklikleri veritabanına işler. Uygulama başlangıcında otomatik migration çalıştırılmaz. Komutlar proje kökünden çalıştırılır; bağlantı `appsettings.json` içindeki `DefaultConnection` ayarından okunur. `vetsystem.db` yerel olarak oluşur, depoya eklenmez. Migration kaynakları ise paylaşılır.

Hayvan sahibi/hayvan CRUD geliştirmesinde şema değişmemişti. Klinik ve hizmet yönetimi için `AddClinicAndServices`, hekim yönetimi için `20261204101029_AddVeterinarianManagement` eklendi. Hekim migration'ı beş hekim yönetimi tablosunu, ilişki kısıtlarını ve mevcut hizmet tablosuna bileşik ilişki anahtarını oluşturur.

`20261205181403_AddIdentityAndAccountLinks`, yedi Identity tablosunu ve sahip/hekim tablolarındaki nullable `ApplicationUserId` alanlarını ekler. Eski sayısal kimlikler ve klinik kayıtları korunur; eski kayıtlara otomatik hesap bağı atanmaz. Hesap bağlantıları null olmayan değerlerde benzersizdir ve `Restrict` ile korunur. `database update` yalnız eksik migration'ları sırayla uygular; veritabanını silerek yeniden kurmak gerekmez. Yükseltme testleri ayrı SQLite veritabanları kullanır.

Global EF aracının sürümü değiştirilmedi. Yerel sürüm `dotnet tool run dotnet-ef --version` ile kontrol edilebilir; gerekirse EF komutları `dotnet tool run dotnet-ef -- migrations list --project Vetsystem.csproj` biçiminde açıkça yerel araçla çalıştırılabilir.

## MVC örneği

`/Klinik/Ornek` isteği, varsayılan rota üzerinden `KlinikController` içindeki `Ornek` action'ına ulaşır. Action bir `KlinikOrnekViewModel` oluşturur ve `return View(model)` ile `Views/Klinik/Ornek.cshtml` dosyasına gönderir. Razor, listedeki kayıtları HTML tabloya dönüştürür. Bu sayfa bir REST API uç noktası değil, HTML döndüren bir MVC sayfasıdır.

## Veritabanı modeli

Klinik entity sınıfları `Models/Entities`, `ApplicationUser` sınıfı `Models/Identity`, context ve migration dosyaları `Data` klasöründedir. `ApplicationDbContext`, `IdentityDbContext<ApplicationUser>` sınıfından türemiştir. ViewModel sınıfları ekrana veri taşır; entity yerine formdan izin verilen alanları alır.

| Tablo | Alanlar |
| --- | --- |
| HayvanSahipleri | Id (PK), Ad, Soyad, Telefon, Eposta, ApplicationUserId (isteğe bağlı, benzersiz FK) |
| EvcilHayvanlar | Id (PK), Ad, Tur, Irk, DogumTarihi, Kilo, HayvanSahibiId (FK) |
| Klinikler | Id (PK), Ad, Telefon, Eposta, Adres, Aciklama |
| KlinikCalismaSaatleri | Id (PK), KlinikId (FK), Gun, AcilisSaati, KapanisSaati, Kapali |
| Hizmetler | Id (PK), KlinikId (FK), Ad, Aciklama, SureDakika, UcretKurus, Aktif |
| Veterinerler | Id (PK), KlinikId (FK), Ad, Soyad, Telefon, Eposta, Aciklama, Aktif, ApplicationUserId (isteğe bağlı, benzersiz FK) |
| Uzmanliklar | Id (PK), Ad, NormalizeAd (benzersiz), Aciklama |
| VeterinerUzmanliklari | VeterinerId ve UzmanlikId (birlikte PK ve ayrı FK'ler) |
| VeterinerHizmetleri | VeterinerId ve HizmetId (birlikte PK), KlinikId; aynı kliniği zorlayan bileşik FK'ler |
| VeterinerMusaitlikleri | Id (PK), VeterinerId (FK), Gun, BaslangicSaati, BitisSaati |
| AspNetUsers | Id (string PK), kullanıcı adı, e-posta, PasswordHash, SecurityStamp, GelistirmeDemoHesabi ve Identity hesap alanları |
| AspNetRoles | Id (PK), rol adı ve normalleştirilmiş rol adı |
| AspNetUserRoles | UserId ve RoleId (birlikte PK ve ayrı FK'ler) |
| AspNetUserClaims / AspNetRoleClaims | Kullanıcıya veya role ait claim kayıtları |
| AspNetUserLogins / AspNetUserTokens | Identity giriş sağlayıcısı ve token tabloları; dış sağlayıcı girişi henüz eklenmedi |

```mermaid
erDiagram
    AspNetUsers o|--o| HayvanSahipleri : "istege bagli hesap bagi"
    AspNetUsers o|--o| Veterinerler : "istege bagli hesap bagi"
    AspNetUsers ||--o{ AspNetUserRoles : "rol uyeligi"
    AspNetRoles ||--o{ AspNetUserRoles : "atanir"
    HayvanSahipleri ||--o{ EvcilHayvanlar : "sahiptir"
    Klinikler ||--o{ KlinikCalismaSaatleri : "calisma plani"
    Klinikler ||--o{ Hizmetler : "sunar"
    Klinikler ||--o{ Veterinerler : "calistirir"
    Veterinerler ||--o{ VeterinerUzmanliklari : "uzmanlasir"
    Uzmanliklar ||--o{ VeterinerUzmanliklari : "atanir"
    Veterinerler ||--o{ VeterinerHizmetleri : "sunar"
    Hizmetler ||--o{ VeterinerHizmetleri : "atanir"
    Veterinerler ||--o{ VeterinerMusaitlikleri : "haftalik plani"
```

Bir sahibin sıfır veya daha fazla evcil hayvanı olabilir. Her evcil hayvanın bir sahibi olmalıdır. `EvcilHayvanlar.HayvanSahibiId`, `HayvanSahipleri.Id` alanına bağlanır ve indekslidir. `Restrict` nedeniyle hayvanı bulunan bir sahip doğrudan silinemez; hayvan kayıtları kendiliğinden silinmez.

Ad, soyad, telefon ve hayvan türü zorunludur. E-posta, ırk ve doğum tarihi bilinmiyorsa boş bırakılabilir. Ad/soyad ve ırk en fazla 80, tür 50, telefon 20, e-posta 254 karakterdir. Doğum tarihi gelecekte olamaz. Kilo 0,01–1000 kg aralığındadır ve SQLite `REAL` türünde tutulur; doğum tarihi C# tarafında `DateOnly?`, SQLite tarafında `TEXT` türündedir.

Data Annotations ve `IValidatableObject`, uygulama doğrulaması içindir; EF Core `SaveChanges` bunları kendiliğinden çalıştırmaz. Form ViewModel'leri MVC tarafından doğrulanır; servis katmanı da kendisine gelen girdileri kayıttan önce doğrular. Böylece gelecekte MVC dışından çağrıldığında da iş kuralları korunur. SQLite'ta uzunluk bilgisi tek başına karakter sınırını zorlamaz. Veritabanı tarafında PK, FK, zorunlu sütunlar ve kilo için ayrıca `CHECK` kuralı bulunur.

### Klinik, çalışma saatleri ve hizmetler

Bu sürümde tek klinik yönetilir. İlk kayıt ve sonraki düzenlemeler aynı klinik üzerinde yapılır. İlişkilerde `KlinikId` kullanıldığı için veri modeli ileride çoklu kliniğe genişletilebilir; çoklu klinik seçim/yönetim ekranı henüz yoktur.

Her klinik için gün tekildir: `(KlinikId, Gun)` üzerinde benzersiz indeks vardır. Form haftanın yedi gününü birer kez ister. Kapalı günün saatleri boş saklanır. Açık günün açılış ve kapanış saati zorunludur; kapanış açılıştan sonra olmalıdır. Saatler dakika hassasiyetindedir; gece yarısını aşan vardiya yoktur. İlişki, gün ve saat kuralları SQLite kısıtlarıyla da desteklenir.

Hizmet süresi 1–1440 dakika, ücret 0–1.000.000 TL aralığındadır. Ücret en fazla iki ondalık basamak içerebilir. C# tarafında `decimal` kullanılır; EF Core değer dönüşümüyle SQLite'ta `UcretKurus` adlı `INTEGER` sütununda saklanır. Örneğin 1250,75 TL, veritabanında 125075 kuruştur. Böylece para için `double` kullanılmaz. Dönüşümün tamlığı SQLite testleriyle doğrulandı. Bu alanlar için istemci ve sunucu doğrulaması bulunur.

Her hizmet bir kliniğe bağlıdır. Klinik ilişkileri `Restrict` kullanır; bağlı hizmetler ve çalışma saatleri kendiliğinden silinmez. Klinik silme ekranı yoktur. Pasif hizmetler yönetim listesinde kalır; henüz randevuya hizmet seçme işlemi geliştirilmedi.

### Veterinerler, uzmanlıklar ve hizmet atamaları

Her hekim mevcut kliniğe bağlıdır. Ad, soyad ve telefon zorunludur; e-posta ve açıklama isteğe bağlıdır. Hekimin kliniği düzenleme formundan değiştirilemez. Hekim kaydı bir kullanıcı hesabı oluşturmaz; Admin mevcut giriş hesabını hekim profiline ayrıca bağlayabilir.

Uzmanlıklar ortak tanımlardır. `VeterinerUzmanliklari` ara tablosuyla bir hekime birçok uzmanlık, bir uzmanlığa birçok hekim bağlanabilir. `(VeterinerId, UzmanlikId)` birleşik anahtarı aynı atamanın tekrarını engeller. Uzmanlık adının kırpılmış, Unicode biçimi düzenlenmiş ve Türkçe kurallarıyla büyük harfe çevrilmiş karşılığı `NormalizeAd` alanında saklanır; benzersiz indeks aynı adın farklı harf büyüklüğüyle tekrar eklenmesini engeller.

`VeterinerHizmetleri` de aynı biçimde hekim ve hizmet arasında çoktan-çoğa ilişki kurar. Aynı hizmet aynı hekime iki kez atanamaz. Bağlantıdaki `KlinikId`, hem hekimin hem hizmetin kliniğiyle bileşik Foreign Key üzerinden eşleşmek zorundadır; farklı kliniğin hizmeti atanamaz. Checkbox seçimini kaldırıp kaydetmek yalnız atamayı kaldırır, hizmet veya uzmanlık tanımını silmez.

Pasif hekim veya hizmete planlama amacıyla atama yapılabilir; mevcut atamalar da pasife alındığında korunur. `HizmetiSunanVeterinerleriGetirAsync`, belirtilen hizmeti sunan hekimlerden yalnız hekimi ve hizmeti aktif olanları döndürür. Bu sorgu tek başına bir saatte randevu alınabileceğini göstermez.

Uzmanlık/hizmet ataması veya müsaitlik kaydı bulunan hekim doğrudan silinemez. Böyle bir hekim, bilgileri düzenlenerek pasife alınabilir. Atanmış uzmanlık ve hizmetler de silinemez; önce atama kaldırılmalıdır. İlişkilerde `Restrict` bulunduğu için bağlı kayıtlar kendiliğinden silinmez.

Hekim listesi ad, soyad veya atanmış uzmanlık adına göre LINQ ile filtrelenir. Bu arama SQLite'ın `Contains` davranışını kullanır ve büyük/küçük harfe duyarlıdır. Örneğin `Ayşe` ve `ayşe` aynı sonucu vermeyebilir. Uzmanlık adının tekrarını denetleyen Türkçe normalleştirme, liste aramasına uygulanmaz.

### Haftalık hekim planı

`VeterinerMusaitlikleri`, bir hekimin haftanın belirli günündeki başlangıç ve bitiş saatini tutar. Gün `DayOfWeek`, saatler C# tarafında `TimeOnly`, SQLite'ta `TEXT` olarak saklanır. Aynı gün 09:00–12:00 ve 13:00–17:00 gibi birden fazla aralık eklenebilir; bunlar yalnız modelin nasıl kullanıldığını gösteren örneklerdir.

Saatler dakika hassasiyetinde olmalıdır. Bitiş başlangıçtan sonra gelmelidir; gece yarısını aşan aralıklar desteklenmez. Kapalı günde aralık tanımlanamaz; başlangıç ve bitiş kliniğin o günkü açık saatleri içinde kalmalıdır. Aynı hekimin aynı gündeki aralıkları çakışamaz. Başka hekimlerin planları birbirinden bağımsızdır.

Çakışma kuralı `mevcutBaşlangıç < yeniBitiş && yeniBaşlangıç < mevcutBitiş` şeklindedir. Aralıklar başlangıcı kapsayıp bitişi dışarıda bıraktığı için 09:00–12:00 ve 12:00–13:00 yan yana tanımlanabilir. Hatalı gün, saat sırası ve dakika biçimi sunucuda doğrulanır; geçerli gün, saat ve aynı aralığın tekrarı için veritabanı kısıtları da bulunur.

Klinik saatleri değiştirilirken tüm hekim planları kontrol edilir. Yeni saatler mevcut bir aralığı dışarıda bırakırsa veya o gün kapatılmak istenirse işlem açıklayıcı hatayla reddedilir; önce hekim planı düzenlenmelidir. Saat kontrolü ve kaydı aynı transaction içinde yapılır.

`GunlukPlanGetirAsync`, seçilen tarihin haftalık gününe ait plan aralıklarını; hekimin aktifliği, kliniğin açık olup olmadığı ve istenirse hizmetin aktifliği/atanmışlığıyla birlikte getirir. Gerçek randevu doluluğunu, hizmet süresine göre boş saatleri veya randevu çakışmalarını hesaplamaz. Bunlar randevu geliştirmesinde eklenecektir.

## CRUD istek akışı

Önce Identity cookie'si doğrulanır, ardından Controller'ın rol veya policy koşulu değerlendirilir. Controller form verisini entity yerine input ViewModel olarak alır ve `ModelState` sonucunu kontrol eder. Yetkili servis rolü ve kaydın kime bağlı olduğunu denetler; iş servisi girdileri doğrulayıp izin verilen alanları entity'ye aktarır. `ApplicationDbContext.SaveChangesAsync` değişikliği SQLite'a yazar. Başarılı POST, detay veya liste sayfasına yönlendirilir; doğrulama hatasında form ve Türkçe hata mesajları tekrar gösterilir. Bulunamayan veya kullanıcının erişemediği kayıtlar HTTP 404 döndürür.

Liste sorguları LINQ ile hazırlanıp EF Core tarafından SQL'e çevrilir. Okuma sorgularında `AsNoTracking`, ilişkili kayıtları getirmek için `Include` kullanılır. Veritabanı çağrıları `async/await` ile beklenir. Formlarda istemci doğrulaması için proje içindeki jQuery Validation dosyaları da kullanılır; sunucu doğrulaması her durumda uygulanır.

### Identity, roller ve kayıt sahipliği

Hayvan sahibi, klinikte takip edilen kişiyi; `ApplicationUser` ise giriş hesabını temsil eder. Bir hesabın en fazla bir sahip profili ve en fazla bir hekim profili olabilir. Her iki profilin `ApplicationUserId` alanı boş kalabilir; böylece hesabı olmayan eski kayıtlar çalışmaya devam eder. Benzersiz indeks yalnız null olmayan bağlantılara uygulanır. Bağlı profili bulunan hesap `Restrict` nedeniyle doğrudan silinemez; klinik kayıtları kendiliğinden silinmez. Hesap silme ekranı henüz yoktur.

Yeni kayıt işlemi kullanıcıyı, sabit Üye rolünü ve yeni sahip profilini tek transaction içinde kaydeder. Başarısızlıkta işlem geri alınır; giriş cookie'si ancak kalıcı kayıt tamamlandıktan sonra oluşturulur. E-posta eşleşmesi eski sahip veya hekim kaydını otomatik sahiplenmek için kullanılmaz. Eski bir klinik kaydını mevcut hesaba yalnız Admin bağlayabilir.

| Rol | İzin verilen işlemler |
| --- | --- |
| Admin | Tüm sahip/hayvan, klinik/hizmet, hekim/uzmanlık, atama ve müsaitlik işlemleri; kullanıcı rolleri ve profil bağlantıları |
| Veteriner | Kendi hekim profilini görüntüleme; ad, soyad, telefon, e-posta ve açıklamasını düzenleme; kendi haftalık müsaitliğini yönetme; kendi kliniği ve hizmetlerini okuma |
| Üye | Kendi sahip profilini ve bu profile bağlı hayvanları listeleme, görüntüleme, ekleme, düzenleme ve mevcut silme kuralları içinde silme |

Veteriner, kendi kaydının aktiflik durumunu, kliniğini, hesap bağını veya uzmanlık/hizmet atamalarını değiştiremez. Modelde hayvan sahibi ile klinik arasında ilişki bulunmadığından Veteriner rolüne sahip/hayvan CRUD yetkisi verilmez. Üye başka bir sahip numarasını forma göndererek hayvan oluşturamaz veya hayvanını başka bir hesaba aktaramaz. Admin bağlantı değişiklikleri ile sahiplik denetimli yazımlar transaction içinde yapılır.

`IIstekKullanicisi` ve `IstekKullanicisi`, kimliği doğrulanmış gerçek HTTP kullanıcısının kimliğini ve rollerini sağlar. Bu bilgi formdan alınmaz. Dependency Injection, mevcut arayüzlere `YetkiliKlinikKayitService`, `YetkiliKlinikYonetimService` ve `YetkiliVeterinerYonetimService` sarmalayıcılarını verir. Bunlar her çağrıda izin kontrolü yapar; mevcut iş servisleri doğrulama ve ilişki kurallarını korur. Kimlik veya izin yoksa servis listeyi boş, tek kaydı null, yazma sonucunu bulunamadı olarak döndürür. Böylece ileride bu arayüzleri çağıracak farklı giriş noktaları da aynı yetki sınırından geçer.

Genel parola kuralı en az 10 karakter, en az dört farklı karakter, büyük harf, küçük harf, rakam ve semboldür; kayıt formunda üst sınır 128 karakterdir. Parola Identity tarafından hash olarak saklanır. Beş başarısız giriş 15 dakika kilitlenmeye neden olur. Bilinmeyen hesap, yanlış parola ve kilitlenme için aynı genel giriş hatası gösterilir. E-posta gönderimi/doğrulaması henüz uygulanmadığı için hesaplar doğrulanmış e-posta olarak sunulmaz.

Giriş cookie'si HttpOnly ve SameSite=Lax kullanır; Production'da Secure zorunludur. Oturum süresi 30 dakikadır ve etkin kullanımda yenilenir. Rol veya profil bağı değiştiğinde güvenlik damgası yenilenir; her istekteki doğrulama eski cookie'yi reddeder. Çıkış yalnız antiforgery korumalı POST isteğidir. Giriş sonrasında dönüş adresi yalnız uygulama içindeki yerel bir adres olabilir.

## Ekran görüntüleri

Ana sayfa, örnek hasta sayfası ve kayıt yönetimi ekranları çalışıyor. Veteriner, uzmanlık, atama ve haftalık plan ekranlarının yanında kayıt, giriş, profil, erişim engellendi ve Admin kullanıcı yönetimi ekranları da mevcut. Henüz ekran görüntüsü eklenmedi. Masaüstü/mobil görsel ve klavye etkileşim kontrolleri tamamlandığında gerçek görüntüler bu bölüme eklenecek.

## REST API

Henüz REST API geliştirilmedi. API hazır olduğunda HTTP metotları, adresler, yetki gereksinimleri, istek ve yanıt örnekleri ile durum kodları burada yer alacak.

## MCP

Henüz MCP sunucusu oluşturulmadı. Sunucu geliştirildiğinde araçların görevleri, girdileri, çıktıları ve bağlantı adımları burada açıklanacak.

## Kontroller

- `tests/Vetsystem.Tests` içindeki önceki sahip/hayvan/klinik/hizmet ve hekim yönetimi senaryoları korunur. Veritabanı testleri bağımsız gerçek SQLite bağlantıları kullanır; mevcut yerel verileri değiştirmez.
- İş kuralı testleri hekim CRUD, uzmanlık/hizmet atamaları, çapraz klinik atamasının reddi, güvenli silme, pasiflik, günlük plan, saat çakışması ve eşzamanlı plan yazımlarını kapsar.
- Identity testleri kayıt, parola kuralları, sabit Üye rolü, eski e-postayla profil sahiplenmenin engellenmesi, giriş/kilitlenme, cookie, çıkış, antiforgery ve dönüş adreslerini denetler.
- Yetki testleri Controller rol/policy koşullarının yanında servislerin sahiplik sınırlarını kontrol eder. Başka kullanıcıya ait kimlik numarası göndererek okuma, güncelleme, silme veya hayvan ekleme girişimleri ayrıca ele alınır.
- Migration testleri Identity ve hesap bağlantısı şemasını, isteğe bağlı benzersiz bağlantıları ve eski kayıtları koruyan yükseltmeyi denetler.
- Son doğrulama: restore başarılı, uygulama build'i 0 hata/0 uyarı; 254/254 otomatik test başarılı (önceki 150 senaryo ve 104 yeni Identity/güvenlik senaryosu). Eski geçici filtreye bağlı 12 kontrol yeni yetkilendirmeye uyarlandı. Production cookie testi, ortak anahtarlarla normal Admin cookie'sini kabul ederken yerel demo cookie'sinin reddedildiğini de doğrular.
- Yerel veritabanına `20261205181403_AddIdentityAndAccountLinks` uygulandı; bekleyen model farkı yok. SQLite integrity ve foreign key kontrolleri temiz. Uygulama tabloları başlangıçta boştu ve aynı kaldı; ayrıca dolu 10 eski tabloyla yapılan yükseltme testi bütün eski kolonları, ID'leri ve ilişkileri korudu. SQLite'ın FK eklerken yaptığı tablo yeniden kurma işlemi için migration öncesi yedek tutuldu.
- Otomatik HTTP testleri gerçek tarayıcıda görsel, native validation, klavye veya ekran okuyucu kontrolünün yerine geçmez. Public sunucuya dağıtım yapılmadı.

Testleri çalıştırmak için:

```sh
dotnet restore tests/Vetsystem.Tests/Vetsystem.Tests.csproj
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
```

## Sonraki adım

Aşı kayıtları ve muayene geçmişini geliştirmek. Gerçek randevu sistemi, REST API ve MCP henüz geliştirilmedi.
