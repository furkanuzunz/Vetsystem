# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. Hayvan sahibi ve evcil hayvan kayıtlarının yanında klinik bilgileri, hizmetler, veteriner hekimler, uzmanlıklar ve haftalık çalışma planları SQLite üzerinde yönetilebiliyor. Kullanıcı girişi, gerçek randevu, aşı ve muayene modülleri henüz geliştirilmedi.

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
- Hayvan formunda veritabanındaki sahipler seçiliyor. Hayvanı bulunan sahibin silinmesi engelleniyor; hayvan başka bir sahibe aktarılabiliyor.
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

`/Klinik/Ornek` sayfasındaki kayıtlar hâlâ her istekte yeniden hazırlanır ve veritabanından okunmaz. Gerçek kayıtlar hayvan sahibi, hayvan, klinik, hizmet ve hekim yönetimi ekranlarında veritabanından okunur. Denemelerde yalnızca kurgusal kayıtlar kullanıldı; örnek hekim veya uzmanlıklar otomatik eklenmez.

Kullanıcı girişi ve roller henüz yoktur. CRUD Controller'ları ortak bir filtreyle yalnızca `Development` ortamında açılır; diğer ortamlarda geçerli CRUD rotaları HTTP 404 döndürür. Bu bir kullanıcı yetkilendirme sistemi değildir. Şimdilik uygulama yalnızca yerel geliştirme ve test için kullanılmalıdır.

Planlananlar:

- Aşı ve muayene geçmişi.
- Randevu oluşturma, güncelleme, iptal etme ve çakışma kontrolü.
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

Veteriner hekimler: http://localhost:5080/Veterinerler

Uzmanlık tanımları: http://localhost:5080/Uzmanliklar

Klinik ekranında önce ad, telefon ve adres kaydedilir. İlk kayıt, haftanın yedi gününü kapalı olarak hazırlar; çalışma saatleri bu ekrandaki bağlantıyla düzenlenir. Ardından hizmet, hekim ve uzmanlık kayıtları eklenebilir. Hekim detayındaki “Uzmanlık ve hizmetler” bölümünden atama, “Haftalık plan” bölümünden saat yönetimi yapılır. Klinik ve örnek kayıtlar uygulama açılışında otomatik oluşturulmaz. Menüdeki Yönetim bölümünden bu ekranlara ulaşılır; hepsi yalnızca Development ortamında açıktır.

Hekim yönetiminde kullanılan adres biçimleri:

| Adres | Açıklama |
| --- | --- |
| `/Veterinerler/Create` | Yeni hekim formu |
| `/Veterinerler/Details/{id}` | Hekim bilgileri; id hekim kaydına aittir |
| `/Veterinerler/Edit/{id}` | Hekim bilgileri ve aktiflik durumu |
| `/Veterinerler/Delete/{id}` | Hekim silme onayı |
| `/Veterinerler/Atamalar/{id}` | Hekimin uzmanlık ve hizmet atamaları |
| `/Uzmanliklar/Create` | Yeni uzmanlık formu |
| `/Uzmanliklar/Details/{id}` | Uzmanlık detayı; id uzmanlık kaydına aittir |
| `/Uzmanliklar/Edit/{id}` | Uzmanlığı düzenleme |
| `/Uzmanliklar/Delete/{id}` | Uzmanlık silme onayı |
| `/Musaitlikler/Index/{id}` | Haftalık plan; id hekim kaydına aittir |
| `/Musaitlikler/Create/{id}` | Hekime yeni saat aralığı; id hekim kaydına aittir |
| `/Musaitlikler/Edit/{id}` | Saat aralığını düzenleme; id müsaitlik kaydına aittir |
| `/Musaitlikler/Delete/{id}` | Saat aralığını silme onayı; id müsaitlik kaydına aittir |

`{id}` bir yer tutucudur; mevcut kaydın bağlantısından seçilir. Olmayan bir kayıt HTTP 404 döndürür. Saat aralığı düzenlenirken başka bir hekime taşınmaz.

CRUD denemesinde önce bir sahip, ardından bu sahibe bağlı bir hayvan oluşturulur. Her iki bölümde de liste üzerindeki bağlantılardan detay, düzenleme ve silme onayı ekranlarına ulaşılır. GET isteği kayıt silmez; silme ancak onay formunun POST isteğiyle yapılır.

Uygulamayı durdurmak için terminalde `Ctrl+C` kullanılır. `http` profili geliştirme ortamında çalışır. Farklı port gerekirse son komuta `--urls http://localhost:5081` eklenebilir.

macOS'ta SDK kullanıcı dizinindeki `.dotnet` klasörüne kuruluysa, aynı terminalde önce şu ayarlar yapılabilir:

```sh
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
```

Bu bilgisayarda SDK 10.0.404 ve .NET 10 çalışma zamanı bu kullanıcı kurulumunda doğrulandı.

### Migration işlemleri

Migration kaynakları sırasıyla `InitialCreate`, `AddClinicAndServices` ve `AddVeterinarianManagement` adlarıyla oluşturuldu. Depoyu indirdikten sonra bunları yeniden oluşturmak gerekmez; `database update` komutu yeterlidir. Son geliştirmede yeni migration oluşturmak ve durumu kontrol etmek için şu komutlar kullanıldı:

```sh
dotnet ef migrations add AddVeterinarianManagement --project Vetsystem.csproj --output-dir Data/Migrations
dotnet ef migrations list --project Vetsystem.csproj
dotnet ef database update --project Vetsystem.csproj
dotnet ef migrations has-pending-model-changes --project Vetsystem.csproj
```

`migrations add`, model değişikliğini C# kaynak dosyalarına dönüştürür. `database update`, bu dosyalardaki uygulanmamış değişiklikleri veritabanına işler. Uygulama başlangıcında otomatik migration çalıştırılmaz. Komutlar proje kökünden çalıştırılır; bağlantı `appsettings.json` içindeki `DefaultConnection` ayarından okunur. `vetsystem.db` yerel olarak oluşur, depoya eklenmez. Migration kaynakları ise paylaşılır.

Hayvan sahibi/hayvan CRUD geliştirmesinde şema değişmemişti. Klinik ve hizmet yönetimi için `AddClinicAndServices`, hekim yönetimi için `20261204101029_AddVeterinarianManagement` eklendi. Yeni migration beş hekim yönetimi tablosunu ve ilişki kısıtlarını oluşturur; mevcut hizmet tablosuna da bileşik ilişki anahtarı ekler. `database update` yalnız eksik migration'ları sırayla uygular. Önceki verileri koruyan yükseltme, ayrı SQLite veritabanındaki testlerle kontrol edilir; veritabanını silerek yeniden kurmak gerekmez.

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
| Veterinerler | Id (PK), KlinikId (FK), Ad, Soyad, Telefon, Eposta, Aciklama, Aktif |
| Uzmanliklar | Id (PK), Ad, NormalizeAd (benzersiz), Aciklama |
| VeterinerUzmanliklari | VeterinerId ve UzmanlikId (birlikte PK ve ayrı FK'ler) |
| VeterinerHizmetleri | VeterinerId ve HizmetId (birlikte PK), KlinikId; aynı kliniği zorlayan bileşik FK'ler |
| VeterinerMusaitlikleri | Id (PK), VeterinerId (FK), Gun, BaslangicSaati, BitisSaati |

```mermaid
erDiagram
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

Her hekim mevcut kliniğe bağlıdır. Ad, soyad ve telefon zorunludur; e-posta ve açıklama isteğe bağlıdır. Hekimin kliniği düzenleme formundan değiştirilemez. Hekim kaydı bir kullanıcı hesabı oluşturmaz.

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

Controller form verisini entity yerine input ViewModel olarak alır ve `ModelState` sonucunu kontrol eder. Servis, kaydı veya seçilen sahibi bulur, kuralları denetler ve izin verilen alanları entity'ye aktarır. `ApplicationDbContext.SaveChangesAsync` değişikliği SQLite'a yazar. Başarılı POST, detay veya liste sayfasına yönlendirilir; doğrulama hatasında form ve Türkçe hata mesajları tekrar gösterilir. Bulunamayan kayıtlar HTTP 404 döndürür.

Liste sorguları LINQ ile hazırlanıp EF Core tarafından SQL'e çevrilir. Okuma sorgularında `AsNoTracking`, ilişkili kayıtları getirmek için `Include` kullanılır. Veritabanı çağrıları `async/await` ile beklenir. Formlarda istemci doğrulaması için proje içindeki jQuery Validation dosyaları da kullanılır; sunucu doğrulaması her durumda uygulanır.

### Gelecekte Identity bağlantısı

Hayvan sahibi, klinikte takip edilen kişiyi temsil eder; giriş hesabı değildir. Bu aşamada Identity paketi veya kullanıcı tablosu eklenmedi. Identity aşamasında `ApplicationDbContext`, `IdentityDbContext<ApplicationUser>` tabanına geçirilebilir. Sahibin mevcut sayısal `Id` alanı korunarak, kullanıcı hesabına isteğe bağlı ve benzersiz bir `ApplicationUserId` dış anahtarı eklenmesi planlanıyor. Böylece hesabı olmayan bir sahip kayıtlı kalabilir; her personelin hayvan sahibi profili olması gerekmez. Hesap silindiğinde klinik kayıtlarının korunması ayrıca yapılandırılacak.

Veteriner hekim kaydı da giriş hesabından ayrıdır. Hekim ve kullanıcı hesabı bağlantısı, Identity ile Admin/Veteriner/Üye rolleri eklenirken ayrıca ele alınacak.

## Ekran görüntüleri

Ana sayfa, örnek hasta sayfası ve kayıt yönetimi ekranları çalışıyor. Veteriner, uzmanlık, atama ve haftalık plan ekranları da mevcut. Henüz ekran görüntüsü eklenmedi. Tarayıcı bağlantısı olmadığı için masaüstü/mobil görsel ve klavye etkileşim kontrolleri tamamlanmadı; gerçek görüntüler daha sonra bu bölüme eklenecek.

## REST API

Henüz REST API geliştirilmedi. API hazır olduğunda HTTP metotları, adresler, yetki gereksinimleri, istek ve yanıt örnekleri ile durum kodları burada yer alacak.

## MCP

Henüz MCP sunucusu oluşturulmadı. Sunucu geliştirildiğinde araçların görevleri, girdileri, çıktıları ve bağlantı adımları burada açıklanacak.

## Kontroller

- `dotnet restore` ve `dotnet build` başarılı; build sonucu 0 hata, 0 uyarı.
- `/`, `/Home/Index` ve `/Klinik/Ornek` istekleri HTTP 200 döndürüyor.
- Ana sayfadaki bağlantılar ve yerel CSS, JavaScript, SVG dosyaları HTTP üzerinden kontrol edildi.
- Tanımlanmayan bir sayfa adresi HTTP 404 döndürüyor.
- `tests/Vetsystem.Tests` projesindeki 150 xUnit testi başarılı: 150 geçti, 0 başarısız. Önceki 73 testin senaryoları korundu; migration testi mevcut migration'ların tamamını denetler. Veritabanı testleri bağımsız gerçek SQLite bağlantıları kullanır; mevcut yerel verileri değiştirmez.
- Testler önceki sahip/hayvan/klinik/hizmet senaryolarının yanında hekim CRUD, klinik ilişkisi, çoklu uzmanlık, hizmet atama/kaldırma, tekrar ve çapraz klinik atamasının reddi, güvenli silme, pasiflik ve günlük plan sorgularını kapsar. Saat sırası, dakika hassasiyeti, kapalı gün, çakışma, açık saat sınırları ve klinik saati değişikliğinde tutarlılık da denetlenir. Ortam filtresi ve POST action'larının antiforgery koruması ayrıca test edilir.
- İki eşzamanlılık testi, ayrı bağlantılarla aynı SQLite dosyasına yazmayı dener. Çakışan iki aralıktan yalnız biri kaydedilir; klinik saatini daraltma ve aralık ekleme yarışı da tutarsız plan oluşturmaz.
- Ayrı bir deneme veritabanında 80 Development HTTP kontrolü geçti: ekranlar, gerçek POST işlemleri, hatalı girdiler, 404, antiforgery, izin verilmeyen ek form alanları ve yönlendirmeler doğrulandı.
- Klinik/hizmet ekranları için ayrıca 55 HTTP kontrolü geçti: ilk klinik, saat hataları, hizmet CRUD, ücret hassasiyeti, arama ve aktif/pasif durumları denetlendi.
- Hekim, uzmanlık ve müsaitlik yönetimi için 121 yeni Development HTTP kontrolü geçti: GET/POST, atamalar, doğrulama, aralık çakışması, 404, antiforgery ve over-posting koruması denetlendi.
- Yerel HTTPS üzerinden 59 Production kontrolü geçti. Önceki ve yeni yönetim action'ları HTTP 404, ana sayfa ve örnek sayfa 200 döndürüyor. Bu kontroller public sunucuya dağıtım içermez; Development filtresi gerçek kullanıcı yetkilendirmesi değildir.
- Yeni saat doğrulama JavaScript'i için 15 fonksiyon kontrolü başarılı. Bu kontroller gerçek tarayıcı, native validation veya klavye testi değildir.
- Üç migration yerel veritabanına uygulandı; bekleyen model değişikliği yok. Önceki beş tablonun satır özetleri aynı kaldı; SQLite bütünlük ve Foreign Key kontrolleri temiz. Önceki şemadan örnek verilerle yükseltme ayrıca bağımsız SQLite testinde doğrulandı. Yeni bir yerel kurulum `dotnet ef database update --project Vetsystem.csproj` ile hazırlanır.

Testleri çalıştırmak için:

```sh
dotnet restore tests/Vetsystem.Tests/Vetsystem.Tests.csproj
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
```

## Sonraki adım

ASP.NET Core Identity ile kullanıcı girişi ve Admin/Veteriner/Üye rollerini eklemek. Hekim ve hayvan sahibi kayıtlarının giriş hesaplarıyla ilişkisi, rol sınırları ve erişim kontrolleri bu geliştirmede ele alınacak. Gerçek randevu sistemi, REST API ve MCP henüz geliştirilmedi.
