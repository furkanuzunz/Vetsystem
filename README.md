# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:** b231200003
- **Ad-soyad:** Furkan Uzun
- **Ders grubu:** A Grubu
- **GitHub:** [furkanuzunz/Vetsystem](https://github.com/furkanuzunz/Vetsystem)

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. Klinik, hizmet, veteriner, haftalık çalışma planı ve sağlık kayıtları SQLite üzerinde yönetiliyor. ASP.NET Core Identity ile kayıt, giriş, çıkış, hesap profili ve Admin/Veteriner/Üye yetkilendirmesi bulunuyor. Randevular hizmet süresi, klinik ve hekim saatleri ile mevcut doluluk dikkate alınarak oluşturuluyor; yetkili hekim veya Admin tarafından onaylanıp tamamlanabiliyor. Geçmişten girilmiş muayene notlarının yanında tamamlanan randevuya bağlı muayene notu da tutuluyor. Aynı uygulamadaki REST API, yetki kapsamına göre veteriner, hayvan, sağlık geçmişi, randevu ve raporları JSON olarak sunuyor. Development ortamındaki MCP sunucusu, aynı servislerden veteriner, uygun saat ve kayıtlı aşı takvimini okuyor; yetkili kullanıcı adına gerçek randevu oluşturuyor.

## Kapsam

Uygulama tek klinik için hazırlanmıştır. Hizmet, veteriner, uzmanlık, sahip, hayvan, aşı, muayene ve randevu ekranlarında rolün izin verdiği CRUD işlemleri bulunur. Bağlı sağlık geçmişi olan kayıtların silinmesi iş kurallarıyla sınırlandırılır; klinik yönetimi tek klinik bilgileri ve çalışma saatlerini düzenler.

| Alan | Uygulanan işlev |
| --- | --- |
| Klinik ve hizmetler | İletişim, haftalık çalışma saatleri, aktiflik, hizmet süresi ve ücret |
| Veterinerler | Uzmanlıklar, hizmet atamaları ve haftalık müsaitlik aralıkları |
| Üyeler ve hayvanlar | Kayıt/giriş, kişisel sahip profili, birden fazla hayvan; tür, ırk, doğum tarihi ve kilo |
| Sağlık geçmişi | Klinik hasta dosyası, aşı/sonraki doz, geçmiş muayene ve tamamlanan randevuya bağlı hekim notu |
| Randevular | Üye/Admin talebi; ilgili Veteriner/Admin onay veya ret; çakışma, süre/ücret kaydı, düzenleme/iptal ve izinli silme |
| REST API | DTO, LINQ filtreleri, sayfalama, uygun saat hesabı ve Admin raporları |
| MCP | Aynı servisleri kullanan üç okuma ve bir randevu oluşturma aracı |

Ekranlar Razor ve Bootstrap ile Quiet Motion tasarımında hazırlanmıştır. Aşağıdaki görüntüler kullanıcı tarafından gerçek Chrome ve Terminal oturumlarından alınmıştır; uygulama verileri kurgusaldır. Ekran görüntüsü bulunması bütün mobil/klavye akışlarının test edildiği anlamına gelmez.

![Admin ana sayfası ve Quiet Motion tasarımı](docs/screenshots/03-admin-ana-sayfa.png)

## Teknolojiler

Şu anda .NET 10, ASP.NET Core MVC, C#, Razor, Bootstrap 5.3.3, SQLite ve Entity Framework Core 10.0.16 kullanılıyor. Bootstrap dosyaları proje içinde bulunuyor; sayfalar için CDN bağlantısı gerekmiyor. Sürüm takibi Git ile yapılıyor. `global.json`, SDK 10.0.404 sürümünü veya aynı özellik bandındaki uygun daha yeni bir yamayı seçiyor.

Veritabanı paketleri `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` ve `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.16 sürümündedir. Migration aracı `dotnet-ef` 10.0.16, kökteki `dotnet-tools.json` ile projeye özeldir. OpenAPI belgesi için resmî `Microsoft.AspNetCore.OpenApi` 10.0.16 kullanılır; Swagger UI eklenmedi. Otomatik testlerde xUnit ve gerçek cookie akışını çalıştıran `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 kullanılır.

Identity paketlerinin 10.0.16 yaması, [GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc) ve [GHSA-fq9x-gv3c-8fxr](https://github.com/advisories/GHSA-fq9x-gv3c-8fxr) duyurularındaki hizmet engelleme açıklarını giderir. NuGet paketlerini güncellemek makinede kurulu ASP.NET Core Runtime'ı güncellemez; uygulamayı çalıştıran ortamda da 10.0.16 veya daha yeni bir .NET 10 güvenlik yaması kullanılmalıdır.

## Mimari ve ortak iş kuralları

MVC Controller HTTP isteğini karşılar; Razor View HTML ekranını, ViewModel ise ekrana veya forma ait veriyi temsil eder. Controller, formdan entity'nin bütün alanlarını almak yerine izin verilen alanları servis katmanına iletir. Dependency Injection, servislerin ihtiyaçlarını constructor üzerinden sağlar. `ApplicationDbContext`, EF Core ile bu nesnelerin SQLite karşılıklarını okur ve yazar.

```mermaid
flowchart LR
    MVC["MVC Controller + Razor + ViewModel"] --> SERVICES["Yetkili uygulama servisleri"]
    API["REST API Controller + DTO"] --> SERVICES
    MCP["MCP araçları + Bearer kimliği"] --> SERVICES
    SERVICES --> RULES["Sahiplik, klinik kapsamı, validation ve randevu kuralları"]
    RULES --> EF["ApplicationDbContext / EF Core"]
    EF --> DB["SQLite: FK, CHECK ve tetikleyiciler"]
```

`IRandevuService` üzerinden uygunluk, çakışma ve durum geçişleri aynı yerde uygulanır. API ve MCP ikinci bir randevu algoritması kullanmaz. Okuma uçları `IApiOkumaService` üzerinden LINQ ve DTO'ları kullanır. MVC'nin ViewModel'i ile API'nin DTO'su farklı sunumlardır; ikisi de erişim kapsamındaki veriyi taşır. MCP araçları veritabanına bağımsız yazmaz. Identity kullanıcısı ve rolü formdaki ID'lerden alınmaz; her giriş noktasında gerçek oturum veya doğrulanmış erişim kimliği kullanılır.

Kaynaklar: [Program.cs](Program.cs), [Controllers](Controllers), [Services](Services), [Mcp](Mcp), [ApplicationDbContext](Data/ApplicationDbContext.cs).

## Kurulum ve çalıştırma

Kaynak kodu ayrı bir klasöre almak için:

```sh
git clone https://github.com/furkanuzunz/Vetsystem.git
cd Vetsystem
dotnet --info
```

Proje .NET 10 SDK gerektirir; [resmî indirme sayfası](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) kullanılabilir. Bu projede doğrulanan SDK 10.0.405, .NET ve ASP.NET Core Runtime sürümü 10.0.16'dır. SDK'nın `global.json` içindeki arama yollarından seçilebildiği, uygulamanın da güncel runtime ile çalıştığı doğrulanmalıdır. `Vetsystem.csproj` dosyasının bulunduğu kök klasörde:

Son macOS arm64 kontrolünde SDK **10.0.405**, kullanıcı kurulumundaki .NET/ASP.NET Core **10.0.16** kullanıldı. Terminaldeki varsayılan `dotnet` başka bir kurulumun host'unu gösterebilir; SDK seçilmesi, aynı host'ta gerekli runtime'ın bulunduğunu tek başına kanıtlamaz. .NET 10 kullanıcı kurulumunuz `$HOME/.dotnet` içindeyse yalnız mevcut terminal oturumu için doğru kurulumu öne alabilirsiniz:

```sh
export PATH="$HOME/.dotnet:$PATH"
dotnet --version
dotnet --list-runtimes
```

`global.json` içindeki `latestPatch` davranışı değiştirilmedi; hedef `net10.0` olarak kalır. Arama yollarından en az biri makinenizdeki gerçek .NET 10 kurulumuyla eşleşmelidir. Son kurulum kontrolü açıkça `$HOME/.dotnet/dotnet` host'u ile yapıldı.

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

Klinik hasta dosyaları: http://localhost:5080/KlinikHastalar

Aşı kayıtları: http://localhost:5080/AsiKayitlari

Muayene geçmişi: http://localhost:5080/MuayeneKayitlari

Randevular: http://localhost:5080/Randevular

Yeni kullanıcı kayıt ekranından Üye hesabı açabilir; hesapla birlikte kendisine bağlı yeni bir sahip profili oluşur. İlk klinik, hizmet, hekim, uzmanlık ve kullanıcı yetkileri Admin tarafından yönetilir. Klinik ekranında önce ad, telefon ve adres kaydedilir. İlk klinik kaydı haftanın yedi gününü kapalı olarak hazırlar; çalışma saatleri bu ekrandaki bağlantıyla düzenlenir. Hekim detayındaki “Uzmanlık ve hizmetler” bölümünden Admin atama yapar; “Haftalık plan” bölümünden Admin veya ilgili hekim saat yönetimi yapar. Klinik ve örnek klinik kayıtları uygulama açılışında otomatik oluşturulmaz.

Sağlık geçmişine başlamak için Admin önce klinik, hayvan sahibi, hayvan ve hekim kayıtlarını hazırlar. Ardından Klinik hasta dosyaları ekranında hayvanı ilgili kliniğe bağlar. Bundan sonra Admin veya o klinikte hesabına bağlı aktif hekimi olan Veteriner aşı/muayene oluşturabilir. Üyenin normal hayvan formundan kayıt eklemesi, veterinerlere otomatik sağlık dosyası erişimi vermez; klinik bağlantısını Admin kurar.

`/KlinikHastalar/Details/{id}` adresindeki numara hayvana aittir. Bu sağlık dosyasında Admin tüm geçmişi, Üye yalnız kendi hayvanının geçmişini, Veteriner ise yalnız yetkili olduğu kliniğin geçmişini görür. Genel hayvan/sahip CRUD ekranları önceki Admin/Üye sınırını korur; Veteriner sağlık kayıtlarına klinik hasta dosyası üzerinden ulaşır.

Randevu için klinik aktif, hizmet aktif ve seçilen hekime atanmış, hekim de aktif olmalıdır. Hayvanın ilgili klinikte Admin tarafından açılmış hasta dosyası bulunmalıdır. Yeni talebi Üye veya Admin oluşturabilir. Üye yalnız kendi hayvanını seçer; Veteriner yeni talep oluşturamaz, kendisine atanmış talepleri görür ve onaylar/reddeder. Bu sınır Controller ile ortak serviste uygulanır; REST API ve MCP üzerinden de aşılamaz. Oluşturma formunda hayvan → hizmet → veteriner → tarih seçildikten sonra uygun saatler yenilenir; boş saat yoksa Türkçe açıklama gösterilir. Kaydetme sırasında seçilen saatin hâlâ uygun olması gerekir.

Randevu ekranlarında kullanılan adresler:

| Adres | Açıklama |
| --- | --- |
| `/Randevular` | Yetki kapsamındaki randevular; tarih, veteriner ve durum filtreleri |
| `/Randevular/Create` | Üye veya Admin: hayvan, hizmet, hekim, tarih ve uygun saatle yeni talep; Veteriner GET/POST erişimi reddedilir |
| `/Randevular/Details/{id}` | Randevunun saatleri, fiyatı, durumu ve izin verilen işlemler |
| `/Randevular/Edit/{id}` | Admin, kayıt sahibi Üye veya atanmış Veteriner: gelecekteki onay bekleyen randevuyu düzenleme |
| `/Randevular/Delete/{id}` | Admin: iptal edilmiş/reddedilmiş, muayenesiz randevuyu kalıcı silme onayı |
| `/Randevular/Onayla/{id}` | Admin veya atanmış Veteriner için onay formu |
| `/Randevular/Reddet/{id}` | Admin veya atanmış Veteriner için red formu |
| `/Randevular/IptalEt/{id}` | Yetkili kullanıcının başlangıçtan önce iptal formu |
| `/Randevular/Tamamla/{id}` | Admin veya atanmış Veteriner için bitişten sonra tamamlama formu |
| `/MuayeneKayitlari/RandevudanEkle/{id}` | Tamamlanan randevu için Admin veya atanmış Veterinerin muayene notu formu; id randevuya aittir |

Bu GET adresleri durumu değiştirmez; işlemler antiforgery korumalı POST ile tamamlanır. `{id}` gerçek randevu kimliğidir. Onaylı ve geçmiş kayıtlar düzenlenmez; tamamlanan randevunun detayından bağlı muayene notuna ulaşılır. Oluşturma sayfasındaki `fetch`, aynı Identity cookie'siyle `/api/v1/randevular/uygun-saatler` adresine yalnız GET gönderir; yazma yine MVC POST üzerinden yapılır. Yükleniyor/boş sonuç/401/403/404 açıklamaları gösterilir; “Seçenekleri sayfada yenile” düğmesi normal Razor akışını kullanır.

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

15 Aralık 2026 kontrolünde bu kullanıcı kurulumunda SDK 10.0.405, .NET ve ASP.NET Core Runtime 10.0.16 doğrulandı. `global.json` değiştirilmedi; aynı özellik bandında `latestPatch` seçimi korunuyor.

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

Etkin yerel demo Admin için `DemoAdmin:StudentNumber` değerinin sonuna `@sakarya.edu.tr` eklenerek de giriş yapılabilir. Bu takma ad mevcut kullanıcı kimliğini/e-postasını değiştirmez; yalnız Development, loopback, etkin demo ayarı, demo işareti ve Admin rolü birlikte sağlanırsa çalışır. Parola yine mevcut Identity doğrulamasından geçer; örnek kısa parola veya öğrenci kimliği kaynak kodda tutulmaz.

### Kurgusal demo verisini hazırlama

Yeni kurulumda demo için ayrı bir SQLite dosyası seçin. Aynı bağlantıyı hem migration komutuna hem uygulama sürecine verin; yalnız port değiştirmek veritabanını ayırmaz. Örnekteki `vetsystem-demo.db` asıl `vetsystem.db` dosyasından ayrıdır:

```sh
ConnectionStrings__DefaultConnection='Data Source=vetsystem-demo.db;Foreign Keys=True' dotnet ef database update --project Vetsystem.csproj
ASPNETCORE_ENVIRONMENT=Development ConnectionStrings__DefaultConnection='Data Source=vetsystem-demo.db;Foreign Keys=True' dotnet run --project Vetsystem.csproj --no-launch-profile --urls http://localhost:5086
```

Kendi kurgusal Development Admin hesabınızı yukarıdaki güvenli User Secrets yöntemiyle hazırlayın; kişisel hesabın parolasını demo verisine taşımayın. İşaretli Development demo hesapları Production'da kullanılamaz; kurgusal verilerle hazırlanan deneme veritabanını Production'a taşımayın. Sonra gerçek uygulama formları üzerinden şu sırayla kayıt girilebilir:

1. Admin ile klinik bilgilerini ve haftalık çalışma saatlerini kaydedin.
2. Hizmetleri ve uzmanlıkları oluşturun; hekimleri kliniğe bağlayıp hizmet/uzmanlık atamalarını ve çalışma saatleri içindeki müsaitliklerini girin.
3. Kayıt ekranından iki kurgusal Üye oluşturun. Ayrı bir kurgusal hesabı Admin kullanıcı yönetiminde Veteriner rolüne ve ilgili hekim profiline bağlayın. Parolaları paylaşılacak dosyalara yazmayın.
4. Üyelerin kendi sahip profilleri üzerinden hayvanları ekleyin. Admin ile hayvan-klinik hasta dosyası bağlarını kurun.
5. Admin veya yetkili Veteriner ile geçmiş tarihli kurgusal aşı/muayene kayıtları girin. Üye ile gelecekteki uygun saatlerden randevu oluşturup hekim onay/red ve iptal durumlarını deneyin.

Sunum ekranlarında mevcut izole demo kullanılmıştır: 1 klinik, 7 hizmet, 5 uzmanlık, 3 hekim, 7 hayvan, 7 aşı, 7 muayene ve 11 randevu. Üye Deniz Örnek’in Misket, Tarçın ve Limon; Üye Ece Kurgusal’ın Pamuk ve Karamel adlı hayvanları bulunur. Toplam sahip/hesap sayıları sonraki yerel kayıtlarla değişebilir; yeni kurulumda bu veriler kendiliğinden eklenmez. Demo veritabanı, hesap parolaları ve erişim tokenları depoya eklenmez.

### Migration işlemleri

Migration kaynakları sırasıyla `InitialCreate`, `AddClinicAndServices`, `AddVeterinarianManagement`, `AddIdentityAndAccountLinks`, `AddHealthRecordsAndClinicPatients`, `AddAppointmentSchedulingAndExamLinks` ve `EnablePendingAppointmentEditing` adlarını kullanır. Depoyu indirdikten sonra mevcut migration'ları yeniden oluşturmak gerekmez; `database update` komutu yeterlidir. Model geliştirilirken yeni migration oluşturma ve durum kontrolü komutları şöyledir:

```sh
dotnet ef migrations list --project Vetsystem.csproj
dotnet ef database update --project Vetsystem.csproj
dotnet ef migrations has-pending-model-changes --project Vetsystem.csproj
```

`migrations add`, yalnız gerçek bir model değişikliği geliştirildiğinde yeni C# kaynakları üretir; mevcut kurulumu çalıştırmak için yeni migration gerekmez. `database update`, mevcut dosyalardaki uygulanmamış değişiklikleri veritabanına işler. Uygulama başlangıcında otomatik migration çalıştırılmaz. Komutlar proje kökünden çalıştırılır; bağlantı `appsettings.json` içindeki `DefaultConnection` ayarından ve varsa ortam değişkeni geçersiz kılmasından okunur. `vetsystem.db` yerel olarak oluşur, depoya eklenmez. Migration kaynakları ise paylaşılır.

Hayvan sahibi/hayvan CRUD geliştirmesinde şema değişmemişti. Klinik ve hizmet yönetimi için `AddClinicAndServices`, hekim yönetimi için `20261204101029_AddVeterinarianManagement` eklendi. Hekim migration'ı beş hekim yönetimi tablosunu, ilişki kısıtlarını ve mevcut hizmet tablosuna bileşik ilişki anahtarını oluşturur.

`20261205181403_AddIdentityAndAccountLinks`, yedi Identity tablosunu ve sahip/hekim tablolarındaki nullable `ApplicationUserId` alanlarını ekler. Eski sayısal kimlikler ve klinik kayıtları korunur; eski kayıtlara otomatik hesap bağı atanmaz. Hesap bağlantıları null olmayan değerlerde benzersizdir ve `Restrict` ile korunur. `database update` yalnız eksik migration'ları sırayla uygular; veritabanını silerek yeniden kurmak gerekmez. Yükseltme testleri ayrı SQLite veritabanları kullanır.

`20261209100311_AddHealthRecordsAndClinicPatients`, `KlinikHastaKayitlari`, `AsiKayitlari` ve `MuayeneKayitlari` tablolarını ekler. Klinik-hasta bağları yeni ara tabloda tutulduğu için eski hayvanlara tahmini klinik ataması yapılmaz. Aşı ve muayeneler gerçek hayvana, kayıtlı klinik-hasta çiftine ve kaydı oluşturan Identity kullanıcısına bağlıdır. Muayenede `(VeterinerId, KlinikId)` birleşik Foreign Key'i, hekimin aynı kliniğe bağlı olmasını veritabanında da zorlar. İlişkiler, indeksler ve kayıt kaynağı/tarih/metin `CHECK` kısıtları migration kaynağında yer alır.

`20261211204120_AddAppointmentSchedulingAndExamLinks`, `Randevular` tablosunu, klinikte varsayılanı açık olan `Aktif` alanını ve muayenede nullable `RandevuId` bağlantısını ekler. Eski geçmiş muayenelerde bağlantı boş kalır. Randevuya bağlı muayenede hayvan, klinik, hekim ve tarih aynı randevuyla eşleşmek zorundadır; null olmayan randevu bağlantısı benzersizdir. SQLite şema değişiklikleri önceki migration kaynakları değiştirilmeden yeni migration içinde tanımlanır.

Bu migration ayrıca yedi SQLite trigger tanımlar. Bunlar doğrudan veritabanı yazımlarında da randevu çakışmasını, geçersiz durum geçişini, rezervasyonun sabit bilgilerinin değiştirilmesini, tamamlanmamış randevuya muayene eklenmesini ve muayenenin randevu bağının sonradan değiştirilmesini engeller. Foreign Key, benzersizlik ve `CHECK` kurallarıyla birlikte çalışırlar. Kullanıcının rolü, sahiplik ve çalışma saati doğrulaması servis katmanında ayrıca uygulanır.

`20261216203804_EnablePendingAppointmentEditing` yalnız rezervasyon snapshot tetikleyicisini günceller: onay bekleyen, muayenesiz bir kaydın rezervasyonu servis işlem bilgisiyle değişebilir; oluşturucu ve oluşturma zamanı ile onaylı/geçmiş snapshot koruması sürer. Tablo/kolon eklenmez, eski altı migration değiştirilmez ve toplam yedi tetikleyici korunur. Yetki, gelecek tarih, saat uygunluğu ve eski form kontrolü aynı SQLite transaction'ı içinde servis tarafından yapılır.

Global EF aracının sürümü değiştirilmedi. Yerel sürüm `dotnet tool run dotnet-ef --version` ile kontrol edilebilir; gerekirse EF komutları `dotnet tool run dotnet-ef -- migrations list --project Vetsystem.csproj` biçiminde açıkça yerel araçla çalıştırılabilir.

## MVC örneği

`/Klinik/Ornek` isteği, varsayılan rota üzerinden `KlinikController` içindeki `Ornek` action'ına ulaşır. Action bir `KlinikOrnekViewModel` oluşturur ve `return View(model)` ile `Views/Klinik/Ornek.cshtml` dosyasına gönderir. Razor, listedeki kayıtları HTML tabloya dönüştürür. Bu sayfa bir REST API uç noktası değil, HTML döndüren bir MVC sayfasıdır.

## Veritabanı modeli

Klinik entity sınıfları `Models/Entities`, `ApplicationUser` sınıfı `Models/Identity`, context ve migration dosyaları `Data` klasöründedir. `ApplicationDbContext`, `IdentityDbContext<ApplicationUser>` sınıfından türemiştir. ViewModel sınıfları ekrana veri taşır; entity yerine formdan izin verilen alanları alır.

| Tablo | Alanlar |
| --- | --- |
| HayvanSahipleri | Id (PK), Ad, Soyad, Telefon, Eposta, ApplicationUserId (isteğe bağlı, benzersiz FK) |
| EvcilHayvanlar | Id (PK), Ad, Tur, Irk, DogumTarihi, Kilo, HayvanSahibiId (FK) |
| Klinikler | Id (PK), Ad, Telefon, Eposta, Adres, Aciklama, Aktif |
| KlinikCalismaSaatleri | Id (PK), KlinikId (FK), Gun, AcilisSaati, KapanisSaati, Kapali |
| Hizmetler | Id (PK), KlinikId (FK), Ad, Aciklama, SureDakika, UcretKurus, Aktif |
| Veterinerler | Id (PK), KlinikId (FK), Ad, Soyad, Telefon, Eposta, Aciklama, Aktif, ApplicationUserId (isteğe bağlı, benzersiz FK) |
| Uzmanliklar | Id (PK), Ad, NormalizeAd (benzersiz), Aciklama |
| VeterinerUzmanliklari | VeterinerId ve UzmanlikId (birlikte PK ve ayrı FK'ler) |
| VeterinerHizmetleri | VeterinerId ve HizmetId (birlikte PK), KlinikId; aynı kliniği zorlayan bileşik FK'ler |
| VeterinerMusaitlikleri | Id (PK), VeterinerId (FK), Gun, BaslangicSaati, BitisSaati |
| KlinikHastaKayitlari | EvcilHayvanId ve KlinikId (birlikte PK ve ayrı FK'ler), OlusturanKullaniciId (FK), OlusturulmaZamani |
| AsiKayitlari | Id (PK), EvcilHayvanId (FK), KlinikId, AsiAdi, UygulamaTarihi, SonrakiDozTarihi (isteğe bağlı), Aciklama, OlusturanKullaniciId (FK), OlusturulmaZamani |
| MuayeneKayitlari | Id (PK), EvcilHayvanId (FK), KlinikId, VeterinerId (FK), MuayeneTarihi, Sikayet, KlinikGozlem, TaniNotu, TedaviOneriNotu, Kaynak, RandevuId (isteğe bağlı, benzersiz FK), OlusturanKullaniciId (FK), OlusturulmaZamani |
| Randevular | Id (PK), KlinikId, EvcilHayvanId, VeterinerId, HizmetId, RandevuTarihi, BaslangicSaati, BitisSaati, HizmetSuresiDakika, HizmetUcreti (INTEGER kuruş), Durum, OlusturanKullaniciId (FK), OlusturulmaZamani, Aciklama, OnayRedKullaniciId (FK), OnayRedZamani, SonIslemKullaniciId (FK), SonIslemZamani, IslemNotu |
| AspNetUsers | Id (string PK), kullanıcı adı, e-posta, PasswordHash, SecurityStamp, GelistirmeDemoHesabi ve Identity hesap alanları |
| AspNetRoles | Id (PK), rol adı ve normalleştirilmiş rol adı |
| AspNetUserRoles | UserId ve RoleId (birlikte PK ve ayrı FK'ler) |
| AspNetUserClaims / AspNetRoleClaims | Kullanıcıya veya role ait claim kayıtları |
| AspNetUserLogins / AspNetUserTokens | Identity giriş sağlayıcısı ve token tabloları; dış sağlayıcı girişi henüz eklenmedi |

Tek klinikli uygulama kullanılır. Klinik için ilk kayıt, görüntüleme, düzenleme ve çalışma saatleri yönetimi vardır; ikinci klinik ve fiziksel klinik silme eklenmez. Rol ve hayvan/randevu sahipliği denetimleri bu seçimden bağımsız korunur.

### ER diyagramı — klinik kayıtları

Aşağıdaki diyagram gerçek tablo ve foreign key ilişkilerini gösterir. `||` tam bir, `o|` sıfır veya bir, `o{` sıfır veya daha fazla kayıttır. `PK` birincil anahtar, `FK` foreign key, `UK` benzersiz alandır. Çoktan çoğa atamalar ara tablolar üzerinden yapılır. Diyagramda alanların ilişkiyi açıklayan bir bölümü gösterilmiştir.

```mermaid
erDiagram
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        int KlinikId FK
        string AsiAdi
        string UygulamaTarihi
        string SonrakiDozTarihi
        string OlusturanKullaniciId FK
    }
    EvcilHayvanlar {
        int Id PK
        string Ad
        string Tur
        string Irk
        string DogumTarihi
        double Kilo
        int HayvanSahibiId FK
    }
    HayvanSahipleri {
        int Id PK
        string Ad
        string ApplicationUserId FK, UK
        string Soyad
    }
    Hizmetler {
        int Id PK
        string Ad
        int KlinikId FK
        int SureDakika
        int UcretKurus
    }
    KlinikCalismaSaatleri {
        int Id PK
        int KlinikId FK
        int Gun
        string AcilisSaati
        string KapanisSaati
        int Kapali
    }
    KlinikHastaKayitlari {
        int EvcilHayvanId PK, FK
        int KlinikId PK, FK
        string OlusturanKullaniciId FK
    }
    Klinikler {
        int Id PK
        string Ad
        int Aktif
    }
    MuayeneKayitlari {
        int Id PK
        int EvcilHayvanId FK
        int Kaynak
        int KlinikId FK
        string MuayeneTarihi FK
        string OlusturanKullaniciId FK
        int RandevuId FK, UK
        int VeterinerId FK
    }
    Randevular {
        int Id PK
        int KlinikId FK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        string RandevuTarihi
        string BaslangicSaati
        string BitisSaati
        int HizmetSuresiDakika
        int HizmetUcreti
        int Durum
        string OlusturanKullaniciId FK
        string OnayRedKullaniciId FK
        string SonIslemKullaniciId FK
    }
    Uzmanliklar {
        int Id PK
        string Ad
    }
    VeterinerHizmetleri {
        int VeterinerId PK, FK
        int HizmetId PK, FK
        int KlinikId FK
    }
    VeterinerMusaitlikleri {
        int Id PK
        int VeterinerId FK
        int Gun
        string BaslangicSaati
        string BitisSaati
    }
    VeterinerUzmanliklari {
        int VeterinerId PK, FK
        int UzmanlikId PK, FK
    }
    Veterinerler {
        int Id PK
        string Ad
        int Aktif
        string ApplicationUserId FK, UK
        int KlinikId FK
        string Soyad
    }
    KlinikHastaKayitlari ||--o{ AsiKayitlari : "EvcilHayvanId + KlinikId"
    EvcilHayvanlar ||--o{ AsiKayitlari : "EvcilHayvanId"
    HayvanSahipleri ||--o{ EvcilHayvanlar : "HayvanSahibiId"
    Klinikler ||--o{ Hizmetler : "KlinikId"
    Klinikler ||--o{ KlinikCalismaSaatleri : "KlinikId"
    Klinikler ||--o{ KlinikHastaKayitlari : "KlinikId"
    EvcilHayvanlar ||--o{ KlinikHastaKayitlari : "EvcilHayvanId"
    Veterinerler ||--o{ MuayeneKayitlari : "VeterinerId + KlinikId"
    Randevular o|--o| MuayeneKayitlari : "RandevuId + EvcilHayvanId + KlinikId + VeterinerId + MuayeneTarihi"
    KlinikHastaKayitlari ||--o{ MuayeneKayitlari : "EvcilHayvanId + KlinikId"
    EvcilHayvanlar ||--o{ MuayeneKayitlari : "EvcilHayvanId"
    Veterinerler ||--o{ Randevular : "VeterinerId + KlinikId"
    KlinikHastaKayitlari ||--o{ Randevular : "EvcilHayvanId + KlinikId"
    Hizmetler ||--o{ Randevular : "HizmetId + KlinikId"
    Veterinerler ||--o{ VeterinerHizmetleri : "VeterinerId + KlinikId"
    Hizmetler ||--o{ VeterinerHizmetleri : "HizmetId + KlinikId"
    Veterinerler ||--o{ VeterinerMusaitlikleri : "VeterinerId"
    Veterinerler ||--o{ VeterinerUzmanliklari : "VeterinerId"
    Uzmanliklar ||--o{ VeterinerUzmanliklari : "UzmanlikId"
    Klinikler ||--o{ Veterinerler : "KlinikId"
```

### ER diyagramı — Identity ve hesap bağlantıları

```mermaid
erDiagram
    AspNetUsers {
        string Id PK
        int GelistirmeDemoHesabi
        string Email
    }
    AspNetRoles {
        string Id PK
        string Name
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    AspNetUserClaims {
        int Id PK
        string UserId FK
        string ClaimType
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        string UserId FK
    }
    AspNetUserTokens {
        string UserId PK, FK
        string LoginProvider PK
        string Name PK
    }
    AspNetRoleClaims {
        int Id PK
        string RoleId FK
        string ClaimType
    }
    HayvanSahipleri {
        int Id PK
        string Ad
        string ApplicationUserId FK, UK
        string Soyad
    }
    Veterinerler {
        int Id PK
        string Ad
        int Aktif
        string ApplicationUserId FK, UK
        int KlinikId FK
        string Soyad
    }
    KlinikHastaKayitlari {
        int EvcilHayvanId PK, FK
        int KlinikId PK, FK
        string OlusturanKullaniciId FK
    }
    AsiKayitlari {
        int Id PK
        string OlusturanKullaniciId FK
    }
    MuayeneKayitlari {
        int Id PK
        string OlusturanKullaniciId FK
    }
    Randevular {
        int Id PK
        string OlusturanKullaniciId FK
        string OnayRedKullaniciId FK
        string SonIslemKullaniciId FK
    }
    __EFMigrationsHistory {
        string MigrationId PK
        string ProductVersion
    }
    __EFMigrationsLock {
        int Id PK
        string Timestamp
    }
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"
    AspNetUsers ||--o{ AspNetUserClaims : "UserId"
    AspNetUsers ||--o{ AspNetUserLogins : "UserId"
    AspNetUsers ||--o{ AspNetUserTokens : "UserId"
    AspNetRoles ||--o{ AspNetRoleClaims : "RoleId"
    AspNetUsers o|--o| HayvanSahipleri : "ApplicationUserId"
    AspNetUsers o|--o| Veterinerler : "ApplicationUserId"
    AspNetUsers o|--o{ Randevular : "OnayRedKullaniciId"
    AspNetUsers o|--o{ Randevular : "SonIslemKullaniciId"
    AspNetUsers ||--o{ AsiKayitlari : "OlusturanKullaniciId"
    AspNetUsers ||--o{ KlinikHastaKayitlari : "OlusturanKullaniciId"
    AspNetUsers ||--o{ MuayeneKayitlari : "OlusturanKullaniciId"
    AspNetUsers ||--o{ Randevular : "OlusturanKullaniciId"
```

İki ER diyagramının birleşimi **23 farklı tabloyu ve 34 gerçek FK ilişkisini doğrudan gösterir**. Model **14 klinik alan tablosu + 7 Identity tablosu + 2 EF altyapı tablosundan** oluşur. Toplam **23 tablo**, **7 migration** ve **7 tetikleyici** vardır; SQLite'ın kendi iç tabloları bu sayıya dahil değildir. EF'in iki altyapı tablosunun diğer tablolara foreign key'i yoktur. Sağlık kayıtları hayvan-klinik birleşik anahtarına, randevu ve hizmet atamaları aynı klinikteki hekim/hizmete bağlanır. Randevudan doğan muayene, randevu/hayvan/klinik/hekim/tarih birleşimiyle tutarlı kalır.

[Veritabanı açıklaması ve 34 gerçek FK kısıtı](docs/VERITABANI.md), [tam ER kaynağı](docs/er-model.mmd). Aşağıdaki Mermaid blokları veritabanının klinik alanını ve Identity ilişkilerini doğrudan gösterir.


Bir sahibin sıfır veya daha fazla evcil hayvanı olabilir. Her evcil hayvanın bir sahibi olmalıdır. `EvcilHayvanlar.HayvanSahibiId`, `HayvanSahipleri.Id` alanına bağlanır ve indekslidir. `Restrict` nedeniyle hayvanı bulunan bir sahip doğrudan silinemez; hayvan kayıtları kendiliğinden silinmez.

Ad, soyad, telefon ve hayvan türü zorunludur. E-posta, ırk ve doğum tarihi bilinmiyorsa boş bırakılabilir. Ad/soyad ve ırk en fazla 80, tür 50, telefon 20, e-posta 254 karakterdir. Doğum tarihi gelecekte olamaz. Kilo 0,01–1000 kg aralığındadır ve SQLite `REAL` türünde tutulur; doğum tarihi C# tarafında `DateOnly?`, SQLite tarafında `TEXT` türündedir.

Data Annotations ve `IValidatableObject`, uygulama doğrulaması içindir; EF Core `SaveChanges` bunları kendiliğinden çalıştırmaz. Form ViewModel'leri MVC tarafından doğrulanır; servis katmanı da kendisine gelen girdileri kayıttan önce doğrular. Böylece gelecekte MVC dışından çağrıldığında da iş kuralları korunur. SQLite'ta uzunluk bilgisi tek başına karakter sınırını zorlamaz. Veritabanı tarafında PK, FK, zorunlu sütunlar ve kilo için ayrıca `CHECK` kuralı bulunur.

### Klinik, çalışma saatleri ve hizmetler

Klinik bilgileri ekranında ilk kayıt ve sonraki düzenlemeler aynı klinik üzerinde yapılır; bu ekran çoklu klinik oluşturma/yönetim arayüzü değildir. Admin aynı formda kliniğin randevu kabulü için aktifliğini yönetir. Yeni alan mevcut kliniklerde varsayılan olarak aktiftir. İlişkilerde `KlinikId` korunur. Sağlık dosyası bağlantı formu mevcut klinik kayıtlarından seçim yapar; hekim ve hasta erişimi daima bu kimliğe göre sınırlandırılır.

Her klinik için gün tekildir: `(KlinikId, Gun)` üzerinde benzersiz indeks vardır. Form haftanın yedi gününü birer kez ister. Kapalı günün saatleri boş saklanır. Açık günün açılış ve kapanış saati zorunludur; kapanış açılıştan sonra olmalıdır. Saatler dakika hassasiyetindedir; gece yarısını aşan vardiya yoktur. İlişki, gün ve saat kuralları SQLite kısıtlarıyla da desteklenir.

Hizmet süresi 1–1440 dakika, ücret 0–1.000.000 TL aralığındadır. Ücret en fazla iki ondalık basamak içerebilir. C# tarafında `decimal` kullanılır; EF Core değer dönüşümüyle SQLite'ta `UcretKurus` adlı `INTEGER` sütununda saklanır. Örneğin 1250,75 TL, veritabanında 125075 kuruştur. Böylece para için `double` kullanılmaz. Dönüşümün tamlığı SQLite testleriyle doğrulandı. Bu alanlar için istemci ve sunucu doğrulaması bulunur.

Her hizmet bir kliniğe bağlıdır. Klinik ilişkileri `Restrict` kullanır; bağlı hizmetler ve çalışma saatleri kendiliğinden silinmez. Klinik silme ekranı yoktur. Pasif hizmetler yönetim listesinde kalır, yeni randevuda seçilemez. Bekleyen veya onaylı randevusu bulunan klinik, hizmet veya hekim pasifleştirilemez. Bu randevuları dışarıda bırakacak saat değişikliği veya gerekli hizmet atamasını kaldırma işlemi de reddedilir; önce ilgili randevular yönetilmelidir.

Tek kliniğin çalışma saatleri ve hizmetlerin süre/ücret bilgileri:

![Tek klinik bilgileri ve haftalık çalışma saatleri](docs/screenshots/05-admin-klinik-bilgileri.png)

![Admin hizmet yönetimi: süre, ücret ve CRUD işlemleri](docs/screenshots/06-admin-hizmetler.png)

### Aşı kayıtları, muayene geçmişi ve klinik hasta dosyası

Bir hayvanın birden fazla aşı ve muayene kaydı olabilir. `EvcilHayvanId` gerçek hayvana bağlanır. Sağlık kaydındaki `(EvcilHayvanId, KlinikId)` çifti ayrıca `KlinikHastaKayitlari` birleşik anahtarına Foreign Key ile bağlanır. Böylece hayvanın dosyası bulunmayan bir klinik adına kayıt yazılamaz. Muayenedeki `(VeterinerId, KlinikId)` çifti de hekimin aynı kliniğe ait birleşik anahtarına bağlanır; başka kliniğin hekimiyle muayene kaydı veritabanı düzeyinde reddedilir. Aynı hayvan-klinik bağlantısı iki kez oluşturulamaz. Bağlantıyı yalnız Admin ekleyebilir veya boşsa ayırabilir; sağlık ya da randevu geçmişi bulunan bağ ayrılamaz. `Restrict`, bağlı kayıtların kendiliğinden silinmesini engeller.

Aşı adı zorunlu ve en fazla 120 karakterdir; açıklama isteğe bağlı ve en fazla 2000 karakterdir. Uygulama ve muayene tarihleri `DateOnly` ile tutulur; boş/default veya gelecekteki tarih kabul edilmez. Bugün hesabı `TimeProvider` üzerinden Europe/Istanbul saatine göre yapılır. Sonraki doz tarihi isteğe bağlıdır ve uygulama tarihinden önce olamaz. Bu tarih Admin veya yetkili Veteriner tarafından girilir; uygulama tıbbi bir sonraki doz tarihi hesaplamaz. Yaklaşanlar filtresi yalnız girilmiş sonraki dozun bugün ile 30 gün sonrası arasında olup olmadığını kontrol eder.

Muayenenin başvuru nedeni zorunlu ve en fazla 1000 karakterdir. Klinik gözlem en fazla 4000, tanı notu en fazla 2000, tedavi/öneri notu en fazla 4000 karakterdir; bu üç alan isteğe bağlıdır. Admin tarihsel kayıt için aynı kliniğe bağlı pasif bir hekimi de seçebilir. Veteriner kendi hesabına bağlı aktif hekim üzerinden kayıt yapar; başka hekim kimliğini forma göndererek onun adına muayene oluşturamaz.

Elle girilmiş eski muayeneler `Kaynak = GecmisKayit` ve `RandevuId = null` olarak korunur. Randevudan oluşturulan muayene `Kaynak = Randevu` kullanır ve yalnız `Tamamlandi` durumundaki randevuya bağlanabilir. Kaynak ve bağlantı formdan serbestçe alınmaz. Hayvan, klinik, veteriner ve muayene tarihi randevudan sunucuda kopyalanır. `(RandevuId, EvcilHayvanId, KlinikId, VeterinerId, MuayeneTarihi)` bileşik Foreign Key'i aynı randevunun kimliklerini ve tarihini zorlar. Null olmayan `RandevuId` benzersiz olduğu için aynı randevuya ikinci muayene eklenemez. Bağlı muayene düzenlenirken hekim ve tarih değiştirilemez.

Kaydı oluşturan kullanıcı kimliği ve UTC oluşturulma zamanı servis tarafından atanır. Form bunları seçemez; düzenleme mevcut kullanıcı bilgisini, hayvanı, kliniği veya kayıt kaynağını değiştirmez. Üye sağlık geçmişinde yetkili kullanıcıya ait giriş adını görmez. Sağlık kayıtları hayvan/tarih ve klinik/tarih, muayeneler ayrıca hekim/tarih indeksleriyle sorgulanır; sonraki doz indeksi yaklaşan tarih filtresini destekler.

`IAsiKaydiService`, `IMuayeneKaydiService`, `IKlinikHastaService` ve `IRandevuService`, aynı yetki ve doğrulama kurallarını gelecekte farklı giriş noktalarında kullanmak için tanımlandı. SQL sorguları kullanıcının yetkisine göre daraltılır; yazma izni kontrolü ve değişiklik aynı SQLite transaction'ında yürütülür. Liste/detay için güvenli DTO'lar döner; Identity parola veya token alanları ekranlara taşınmaz.

Üye kendi hayvanının türünü, ırkını, doğum tarihini, kilosunu ve aşı geçmişini görebilir:

![Üye Misket detayları ve tarihli aşı kayıtları](docs/screenshots/15-uye-misket-detay-ve-asi.png)

Misket’in kayıtlı aşıları, sonraki doz tarihleri ve geçmiş muayenesi:

![Üye ekranında Misket aşı ve muayene geçmişi](docs/screenshots/16-uye-misket-asi-ve-muayene.png)

Tarçın’ın 16 Aralık 2026 tarihli tamamlanan randevusuna bağlı gerçek kurgusal muayene notu:

![Veteriner ekranında tamamlanan randevuya bağlı hekim notu](docs/screenshots/22-veteriner-muayene-detayi.png)

### Randevu, uygun saat ve durumlar

`Randevu`, bir hayvanın belirli klinikte, hizmet ve veterinere bağlı zaman rezervasyonudur. Tarih `DateOnly`, başlangıç ve bitiş `TimeOnly` ile tutulur. Bu değerler Europe/Istanbul yerel saatidir; oluşturulma, onay/red ve son işlem zamanları UTC `DateTimeOffset` değerleridir. Bugün ve şu an hesabı ortak `IKlinikTakvimi` üzerinden yapılır; sunucunun bulunduğu saat dilimi esas alınmaz. Başlangıç tam dakika olmalı ve şu andan ileride olmalıdır. Gece yarısını aşan randevu desteklenmez.

Formdan hizmet süresi, ücret, bitiş, durum, klinik veya oluşturucu kullanıcı seçilmez. `RandevuService`, hizmeti veritabanından yükler; kliniği hizmetten, süreyi ve ücreti o andaki hizmet kaydından alır. Bitişi başlangıca hizmet süresini ekleyerek hesaplar. `HizmetSuresiDakika` ve `HizmetUcreti` ayrı saklandığı için hizmet fiyatı veya süresi daha sonra değişse de eski randevu aynı kalır. C# fiyatı `decimal`, SQLite karşılığı `INTEGER` kuruştur; örneğin 1250,75 TL, 125075 olarak saklanır.

Uygun saat hesabı önce aktif klinik, aktif hizmet, aktif hekim, hizmet ataması ve klinik-hasta bağlantısını doğrular. Seçilen günün klinik saatleriyle hekimin çalışma aralıkları birlikte kullanılır. Her tam dakika olası başlangıç olarak değerlendirilir. Hizmetin tamamı hem klinik saatlerine hem de hekimin tek bir çalışma aralığına sığmalıdır; öğle arasını atlayıp iki aralığı birleştirmek yoktur. Örneğin 09:00–12:00 aralığında 60 dakikalık hizmet 11:00'de başlayabilir; 11:30'da başlayamaz.

Çakışma için `[başlangıç, bitiş)` aralığı kullanılır: `yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis`. Önceki randevunun bittiği dakikada başlayan yeni randevu, diğer kurallar uygunsa kabul edilir. `OnayBekliyor`, `Onaylandi` ve `Tamamlandi` doluluk olarak hesaba katılır. `Reddedildi` ile `IptalEdildi` saati serbest bırakır; geçmiş satırı silinmez.

Başlangıç anına ulaşmış, hâlâ `OnayBekliyor` olan taleplerin durumu otomatik değiştirilmez. Detayda Admin/ilgili Veteriner için neden artık onaylanamadığı, Üye için yeni talep oluşturabileceği açıklanır; yetkili reddetme işlemi açık kalır. Listede ayrı “Zamanı geçti” bilgisi gösterilir. Bu bilgi yeni bir veritabanı durumu değildir; mevcut `IKlinikTakvimi` ve `Europe/Istanbul` hesabından üretilir.

| Başlangıç durumu | İşlem / sonuç | Yetki ve zaman koşulu |
| --- | --- | --- |
| Yeni talep | `OnayBekliyor` | Üye veya Admin; yetkili hayvan, hizmet ve hekim; gelecekte uygun saat |
| `OnayBekliyor` | `Onaylandi` | Admin veya atanmış aktif Veteriner; başlangıçtan önce tüm uygunluk kuralları tekrar doğrulanır |
| `OnayBekliyor` | `Reddedildi` | Admin veya atanmış aktif Veteriner |
| `OnayBekliyor` / `Onaylandi` | `IptalEdildi` | Admin, atanmış aktif Veteriner veya hayvanın Üye sahibi; başlangıçtan önce |
| `Onaylandi` | `Tamamlandi` | Admin veya atanmış aktif Veteriner; bitiş saati gelmiş olmalı |
| `Reddedildi` / `IptalEdildi` / `Tamamlandi` | Yeni duruma geçiş yok | Son durumlar yeniden beklemeye alınamaz |

Üye onay, red veya tamamlama yapamaz. Onay sırasında mevcut randevu kendi kendisiyle çakışma sayılmaz ve kayıtlı hizmet süresi kullanılır; güncel hizmet fiyatı eski fiyata yazılmaz. Onay/red yapan kullanıcı ve UTC zamanı saklanır. Daha sonraki iptal/tamamlamada bu alanlar korunur; son işlem için ayrı kullanıcı, zaman ve isteğe bağlı not alanları güncellenir.

Boş saat listesini görmek rezervasyon oluşturmaz. Kaydetme veya durum değiştirme işleminde SQLite yazma transaction'ı kimlik ve uygunluk sorgularından önce açılır. Böylece aynı veritabanına yazan istekler sırayla kontrol edilir; uygunluk denetimi ve kayıt aynı işlemde yapılır. Durum alanı ayrıca EF Core concurrency token olarak kullanılır; izlenen eski bir entity varsa durum işlemi içinde yeniden yüklenir. Kilit, ilişki ve eşzamanlı değişiklik hataları teknik ayrıntılar yerine Türkçe işlem sonucu döndürür.

Üyenin yeni talep formu aşağıdadır. Bu görüntüde seçim yapılmadığı için uygun saat sonucu gösterilmez; gerçek saat yanıtı MCP kanıtında ayrıca görülebilir.

![Üye yeni randevu formu](docs/screenshots/18-uye-yeni-randevu.png)

İlgili Veteriner, gelecekteki bekleyen talebin kayıtlı ücret/süresini ve onay/ret işlemlerini görebilir. Görüntüdeki düğmeler işlem sonucunun kanıtı değildir; durum geçişleri HTTP testlerinde doğrulanır.

![Veterinerin kendi bekleyen randevusunda onay ve ret işlemleri](docs/screenshots/20-veteriner-randevu-onay.png)

### Veterinerler, uzmanlıklar ve hizmet atamaları

Her hekim mevcut kliniğe bağlıdır. Ad, soyad ve telefon zorunludur; e-posta ve açıklama isteğe bağlıdır. Hekimin kliniği düzenleme formundan değiştirilemez. Hekim kaydı bir kullanıcı hesabı oluşturmaz; Admin mevcut giriş hesabını hekim profiline ayrıca bağlayabilir.

Uzmanlıklar ortak tanımlardır. `VeterinerUzmanliklari` ara tablosuyla bir hekime birçok uzmanlık, bir uzmanlığa birçok hekim bağlanabilir. `(VeterinerId, UzmanlikId)` birleşik anahtarı aynı atamanın tekrarını engeller. Uzmanlık adının kırpılmış, Unicode biçimi düzenlenmiş ve Türkçe kurallarıyla büyük harfe çevrilmiş karşılığı `NormalizeAd` alanında saklanır; benzersiz indeks aynı adın farklı harf büyüklüğüyle tekrar eklenmesini engeller.

`VeterinerHizmetleri` de aynı biçimde hekim ve hizmet arasında çoktan-çoğa ilişki kurar. Aynı hizmet aynı hekime iki kez atanamaz. Bağlantıdaki `KlinikId`, hem hekimin hem hizmetin kliniğiyle bileşik Foreign Key üzerinden eşleşmek zorundadır; farklı kliniğin hizmeti atanamaz. Checkbox seçimini kaldırıp kaydetmek yalnız atamayı kaldırır, hizmet veya uzmanlık tanımını silmez.

Pasif hekim veya hizmete planlama amacıyla atama yapılabilir; mevcut atamalar da pasife alındığında korunur. `HizmetiSunanVeterinerleriGetirAsync`, belirtilen hizmeti sunan hekimlerden yalnız hekimi ve hizmeti aktif olanları döndürür. Bu sorgu tek başına bir saatte randevu alınabileceğini göstermez.

Uzmanlık/hizmet ataması, müsaitlik, muayene veya randevu kaydı bulunan hekim doğrudan silinemez. Bekleyen/onaylı randevusu yoksa hekim bilgileri düzenlenerek pasife alınabilir. Atanmış uzmanlık ve hizmetler de silinemez; önce gerekli atamalar ve randevu ilişkileri değerlendirilmelidir. İlişkilerde `Restrict` bulunduğu için bağlı kayıtlar kendiliğinden silinmez.

Hekim listesi ad, soyad veya atanmış uzmanlık adına göre LINQ ile filtrelenir. Bu arama SQLite'ın `Contains` davranışını kullanır ve büyük/küçük harfe duyarlıdır. Örneğin `Ayşe` ve `ayşe` aynı sonucu vermeyebilir. Uzmanlık adının tekrarını denetleyen Türkçe normalleştirme, liste aramasına uygulanmaz.

Admin, hekimlerin uzmanlıklarını ve haftalık planlarına erişimi yönetir:

![Veterinerler ve atanmış uzmanlıkları](docs/screenshots/07-admin-veterinerler.png)

![Admin uzmanlık tanımları ve yönetim işlemleri](docs/screenshots/08-admin-uzmanliklar.png)

### Haftalık hekim planı

`VeterinerMusaitlikleri`, bir hekimin haftanın belirli günündeki başlangıç ve bitiş saatini tutar. Gün `DayOfWeek`, saatler C# tarafında `TimeOnly`, SQLite'ta `TEXT` olarak saklanır. Aynı gün 09:00–12:00 ve 13:00–17:00 gibi birden fazla aralık eklenebilir; bunlar yalnız modelin nasıl kullanıldığını gösteren örneklerdir.

Saatler dakika hassasiyetinde olmalıdır. Bitiş başlangıçtan sonra gelmelidir; gece yarısını aşan aralıklar desteklenmez. Kapalı günde aralık tanımlanamaz; başlangıç ve bitiş kliniğin o günkü açık saatleri içinde kalmalıdır. Aynı hekimin aynı gündeki aralıkları çakışamaz. Başka hekimlerin planları birbirinden bağımsızdır.

Çakışma kuralı `mevcutBaşlangıç < yeniBitiş && yeniBaşlangıç < mevcutBitiş` şeklindedir. Aralıklar başlangıcı kapsayıp bitişi dışarıda bıraktığı için 09:00–12:00 ve 12:00–13:00 yan yana tanımlanabilir. Hatalı gün, saat sırası ve dakika biçimi sunucuda doğrulanır; geçerli gün, saat ve aynı aralığın tekrarı için veritabanı kısıtları da bulunur.

Klinik saatleri değiştirilirken tüm hekim planları kontrol edilir. Yeni saatler mevcut bir aralığı dışarıda bırakırsa veya o gün kapatılmak istenirse işlem açıklayıcı hatayla reddedilir; önce hekim planı düzenlenmelidir. Saat kontrolü ve kaydı aynı transaction içinde yapılır.

`GunlukPlanGetirAsync`, seçilen tarihin haftalık gününe ait plan aralıklarını; hekimin aktifliği, kliniğin açık olup olmadığı ve istenirse hizmetin aktifliği/atanmışlığıyla birlikte getirir. Bu eski metot planı gösterir. Gerçek randevu doluluğunu ve hizmet süresine göre uygun başlangıçları `IRandevuService.UygunSaatlerAsync` hesaplar. Bekleyen veya onaylı randevuyu çalışma aralığı dışında bırakacak müsaitlik düzenleme/silme işlemi reddedilir.

## CRUD istek akışı

CRUD; ekleme, okuma, düzenleme ve silme işlemleridir. Silme ekranı önce onay ister; gerçek değişiklik antiforgery korumalı POST ile yapılır. İş kuralı nedeniyle silinemeyen bağlı kayıt hata mesajıyla korunur.

| Kayıt | MVC kaynağı | Ekle / oku / düzenle / sil | Yetki ve temel sınır |
| --- | --- | --- | --- |
| Hizmet | [HizmetlerController](Controllers/HizmetlerController.cs) | Tam CRUD | Yazma Admin; hekim klinik kapsamından okur. Atama/geçmiş bulunan hizmet silinmez. |
| Veteriner | [VeterinerlerController](Controllers/VeterinerlerController.cs) | Tam CRUD | Admin yönetir; hekim kendi profilini sınırlı düzenler. İlişkili hekim silinmez. |
| Evcil hayvan | [EvcilHayvanlarController](Controllers/EvcilHayvanlarController.cs) | Tam CRUD | Admin veya kendi hayvanında Üye; sağlık/randevu ilişkileri korunur. |
| Aşı | [AsiKayitlariController](Controllers/AsiKayitlariController.cs) | Tam CRUD | Admin/yetkili hekim ekler ve izin sınırında düzenler; silme Admin. Üye yalnız kendi hayvanını okur. |
| Randevu | [RandevularController](Controllers/RandevularController.cs) | Tam CRUD | Gelecekteki bekleyen talep düzenlenir; fiziksel silme yalnız Admin ve iptal/red+muayenesiz kayıt. |
| Hayvan sahibi | [HayvanSahipleriController](Controllers/HayvanSahipleriController.cs) | Tam CRUD | Admin veya kendi profilinde Üye; hayvanı bulunan sahip silinmez. |
| Muayene | [MuayeneKayitlariController](Controllers/MuayeneKayitlariController.cs) | Tam CRUD | Admin/yetkili hekim oluşturur; hekim yalnız izinli kaydını düzenler. Silme Admin. |
| Klinik | [KlinikYonetimiController](Controllers/KlinikYonetimiController.cs) | Tek klinik için ilk kayıt, okuma ve düzenleme | Admin çalışma saatleriyle birlikte yönetir; fiziksel klinik silme ekranı yoktur. |

Önce Identity cookie'si doğrulanır, ardından Controller'ın rol veya policy koşulu değerlendirilir. Controller form verisini entity yerine input ViewModel olarak alır ve `ModelState` sonucunu kontrol eder. Yetkili servis rolü ve kaydın kime bağlı olduğunu denetler; iş servisi girdileri doğrulayıp izin verilen alanları entity'ye aktarır. `ApplicationDbContext.SaveChangesAsync` değişikliği SQLite'a yazar. Başarılı POST, detay veya liste sayfasına yönlendirilir; doğrulama hatasında form ve Türkçe hata mesajları tekrar gösterilir. Bulunamayan veya kullanıcının erişemediği kayıtlar HTTP 404 döndürür.

Liste sorguları LINQ ile hazırlanıp EF Core tarafından SQL'e çevrilir. Okuma sorgularında `AsNoTracking`, ilişkili kayıtları getirmek için `Include` kullanılır. Veritabanı çağrıları `async/await` ile beklenir. Formlarda istemci doğrulaması için proje içindeki jQuery Validation dosyaları da kullanılır; sunucu doğrulaması her durumda uygulanır.

### Identity, roller ve kayıt sahipliği

Hayvan sahibi, klinikte takip edilen kişiyi; `ApplicationUser` ise giriş hesabını temsil eder. Bir hesabın en fazla bir sahip profili ve en fazla bir hekim profili olabilir. Her iki profilin `ApplicationUserId` alanı boş kalabilir; böylece hesabı olmayan eski kayıtlar çalışmaya devam eder. Benzersiz indeks yalnız null olmayan bağlantılara uygulanır. Bağlı profili bulunan hesap `Restrict` nedeniyle doğrudan silinemez; klinik kayıtları kendiliğinden silinmez. Hesap silme ekranı henüz yoktur.

Yeni kayıt işlemi kullanıcıyı, sabit Üye rolünü ve yeni sahip profilini tek transaction içinde kaydeder. Başarısızlıkta işlem geri alınır; giriş cookie'si ancak kalıcı kayıt tamamlandıktan sonra oluşturulur. E-posta eşleşmesi eski sahip veya hekim kaydını otomatik sahiplenmek için kullanılmaz. Eski bir klinik kaydını mevcut hesaba yalnız Admin bağlayabilir.

| Rol | İzin verilen işlemler |
| --- | --- |
| Admin | Tüm sahip/hayvan, klinik/hizmet, hekim/uzmanlık, atama ve müsaitlik işlemleri; kullanıcı rolleri/profil bağları, klinik-hasta bağları ve aşı/muayene yönetimi; tüm randevuları yönetme |
| Veteriner | Kendi hekim profili/planı; kendi kliniği/hizmetlerini ve sağlık geçmişini okuma; kendi oluşturduğu sağlık kaydını izin sınırında ekleme/düzenleme; yalnız kendi aktif hekim kimliğine atanmış randevuları görme, onaylama/reddetme ve diğer izinli durum işlemleri; yeni randevu oluşturamaz; sağlık kaydı silemez |
| Üye | Kendi sahip profili/hayvan CRUD ve sağlık geçmişini okuma; kendi hayvanı için açık klinik dosyası üzerinden randevu oluşturma, görme ve zaman koşuluyla iptal; klinik notları ve klinik-hasta bağlarını değiştiremez |

Veteriner, kendi kaydının aktiflik durumunu, kliniğini, hesap bağını veya uzmanlık/hizmet atamalarını değiştiremez. Genel sahip/hayvan CRUD yetkisi Veteriner rolüne açılmaz. Sağlık dosyasında yalnız açık Admin klinik-hasta bağı ve hesabına bağlı aktif hekim kliniği üzerinden erişir. Aynı klinikteki başka kullanıcının oluşturduğu sağlık kaydını okuyabilir; düzenleme yalnız kendi oluşturduğu kayıtta ve muayene için kendi hekim kimliğinde mümkündür. Üye başka bir sahip numarasını forma göndererek hayvan oluşturamaz veya hayvanını başka bir hesaba aktaramaz. Admin bağlantı değişiklikleri ile sahiplik denetimli yazımlar transaction içinde yapılır.

Randevu erişimi sağlık geçmişinden daha dardır: Veteriner aynı kliniğin bütün randevularını göremez; yalnız kendi aktif hekim kimliğine atanmış olanları kullanır. Üye de yalnız kendi hayvanının randevusunu görür. URL veya formdaki randevu/hayvan/hizmet/hekim kimlikleri değiştirilse de servis sorgusu sahiplik, atama ve klinik-hasta bağını denetler. Klinik kimliği hizmetten, işlem yapan kullanıcı gerçek Identity oturumundan belirlenir. Bitiş, ücret, süre ve durum forma eklenerek değiştirilemez. Tüm durum değişiklikleri ve muayene notu yazımı antiforgery korumalı POST işlemleridir.

`IIstekKullanicisi` ve `IstekKullanicisi`, kimliği doğrulanmış gerçek HTTP kullanıcısının kimliğini ve rollerini sağlar. Bu bilgi formdan alınmaz. Dependency Injection, mevcut arayüzlere `YetkiliKlinikKayitService`, `YetkiliKlinikYonetimService` ve `YetkiliVeterinerYonetimService` sarmalayıcılarını verir. Bunlar her çağrıda izin kontrolü yapar; mevcut iş servisleri doğrulama ve ilişki kurallarını korur. Kimlik veya izin yoksa servis listeyi boş, tek kaydı null, yazma sonucunu bulunamadı olarak döndürür. Böylece ileride bu arayüzleri çağıracak farklı giriş noktaları da aynı yetki sınırından geçer.

Genel parola kuralı en az 10 karakter, en az dört farklı karakter, büyük harf, küçük harf, rakam ve semboldür; kayıt formunda üst sınır 128 karakterdir. Parola Identity tarafından hash olarak saklanır. Beş başarısız giriş 15 dakika kilitlenmeye neden olur. Bilinmeyen hesap, yanlış parola ve kilitlenme için aynı genel giriş hatası gösterilir. E-posta gönderimi/doğrulaması henüz uygulanmadığı için hesaplar doğrulanmış e-posta olarak sunulmaz.

Giriş cookie'si HttpOnly ve SameSite=Lax kullanır; Production'da Secure zorunludur. Oturum süresi 30 dakikadır ve etkin kullanımda yenilenir. Rol veya profil bağı değiştiğinde güvenlik damgası yenilenir; her istekteki doğrulama eski cookie'yi reddeder. Çıkış yalnız antiforgery korumalı POST isteğidir. Giriş sonrasında dönüş adresi yalnız uygulama içindeki yerel bir adres olabilir.

## Gerçek ekran görüntüleri

Bu raporda **13 gerçek görüntü**, ilgili işlevlerin açıklamaları altında gösterilir. Kaynaklar 18 Aralık 2026 tarihinde kullanıcı tarafından sağlanan Chrome ekranları, resmî MCP Inspector CLI ve MCP canlı sunum istemcisi Terminal görüntüleridir. Uygulama ekranları izole `http://localhost:5086` ortamına aittir; görüntüler üzerinde içerik değişikliği yapılmamıştır.

Üye, tek satırlık yönetim listesi yerine kendi sahip profilini ve birden fazla hayvanını görür:

![Üye Deniz Örnek’in sahip profili ve üç hayvanı](docs/screenshots/13-uye-sahip-profilim.png)

[Kontrol edilen diğer gerçek görüntüler ve kapsamları](docs/EKRAN_GORUNTULERI.md) arasında Admin yönetim menüsü, randevu listeleri, geçmiş talep uyarısı ve Veteriner muayene listesi bulunur. Parola alanı dolu giriş görüntüsü ile kişisel veri içerebilen kullanıcı listesi yayın kapsamına alınmamıştır.

## REST API

API, mevcut MVC uygulamasının içindedir. `[ApiController]`, `ControllerBase` ve attribute routing kullanır; Razor yerine JSON döndürür. `MapControllers` ile `/api/v1/...` adresleri eşlenir. Entity'ler doğrudan serileştirilmez. Yanıt DTO'ları yalnız gerekli alanları içerir; kullanıcı kimlikleri, parola hash'leri ve security stamp alanları çıkmaz. İstek DTO'ları, kullanıcıdan seçilmesi gereken alanlarla sınırlıdır. Bilinmeyen JSON yazma alanları 400 ile reddedilir.

### Adresler ve yetki

Tablodaki bütün adresler oturum gerektirir. Admin kayıtların tamamını; Üye kendi hayvanlarını, sağlık geçmişini ve randevularını görür. Veteriner hayvan/sağlık dosyalarında kendi aktif hekim kaydının kliniğiyle, randevularda ise kendisine atanmış kayıtlarla sınırlıdır. Üye, kendi hayvanının hasta dosyası bulunan aktif kliniğin aktif hekimlerini görebilir. Gizlenen kayıt, olmayan kayıtla aynı 404 yanıtını verir.

| Metot | Adres | İşlem |
| --- | --- | --- |
| GET | `/api/v1/veterinerler` | Yetki kapsamındaki hekimleri filtrele ve sayfala |
| GET | `/api/v1/veterinerler/{id}` | Hekim DTO'su |
| GET | `/api/v1/veterinerler/{id}/musaitlik` | Hizmet süresine uygun gerçek boş başlangıç saatleri |
| GET | `/api/v1/hayvanlar` | Yetki kapsamındaki hayvanları filtrele ve sayfala |
| GET | `/api/v1/hayvanlar/{id}` | Hayvan DTO'su |
| GET | `/api/v1/hayvanlar/{id}/asilar` | Klinik/sahiplik kapsamındaki aşı geçmişi |
| GET | `/api/v1/hayvanlar/{id}/muayeneler` | Klinik/sahiplik kapsamındaki muayene geçmişi |
| GET | `/api/v1/randevular` | Randevu filtreleme ve sayfalama |
| GET | `/api/v1/randevular/{id}` | Randevu DTO'su |
| POST | `/api/v1/randevular` | Üye veya Admin: yeni randevu; 201 ve Location. Veteriner oluşturamaz |
| GET | `/api/v1/randevular/uygun-saatler` | Yetkili hayvan/hizmet/hekim için gerçek boş saatler |
| POST | `/api/v1/randevular/{id}/onayla` | Admin veya atanmış Veteriner |
| POST | `/api/v1/randevular/{id}/reddet` | Admin veya atanmış Veteriner |
| POST | `/api/v1/randevular/{id}/iptal-et` | Mevcut servis kurallarına göre yetkili kullanıcı |
| POST | `/api/v1/randevular/{id}/tamamla` | Admin veya atanmış Veteriner; bitmiş onaylı randevu |
| GET | `/api/v1/raporlar/randevular` | Yalnız Admin: durum toplamları ve hekim grupları |
| GET | `/api/v1/raporlar/hizmetler` | Yalnız Admin: hizmet dağılımı ve kayıtlı ücret toplamı |
| GET | `/api/v1/oturum/antiforgery` | Mevcut oturuma bağlı token ve başlık adı |

API üzerinden hayvan/sağlık kaydı CRUD, randevu yeniden zamanlama veya PUT/PATCH/DELETE eklenmedi. Bunların uygulanmış endpoint'leri yoktur.

### Cookie ve antiforgery

JWT veya ayrı bir kimlik sistemi yoktur. Önce mevcut `/Hesap/Giris` formunda oturum açılır; giriş formunun kendi antiforgery token'ı kullanılır. Aynı Identity cookie'si API'de de geçerlidir. Anonim API isteği **401**, yanlış işlem rolü **403** döndürür; MVC giriş sayfasına 302 yönlendirme yapmaz. Mevcut MVC sayfalarının yönlendirme davranışı korunur.

JSON ile yazmadan önce `GET /api/v1/oturum/antiforgery` çağrılır. Yanıt `{ "token": "OTURUMA_BAGLI_TOKEN", "headerName": "X-CSRF-TOKEN" }` biçimindedir. Buradaki metin sahte yer tutucudur. Cookie korunarak token, POST isteğinin `X-CSRF-TOKEN` başlığına eklenir. Eksik, yanlış veya başka oturuma ait token 400'dür. CORS açılmadı; SameSite veya JSON içerik türü, antiforgery yerine kullanılmaz. API ve token yanıtları önbelleğe alınmaması için `no-store` döner.

Aşağıdaki örnek mevcut oturumla, aynı origin'deki tarayıcı konsolunda kullanılabilir. Kimlikler ve tarih temsildir; gerçek ve erişime izin verilen kayıtlarla değiştirilmelidir:

```js
const istek = {
  evcilHayvanId: 1, hizmetId: 1, veterinerId: 1,
  randevuTarihi: "2030-06-03", baslangicSaati: "09:00:00",
  aciklama: "Temsili kontrol randevusu"
};
const tokenYaniti = await fetch("/api/v1/oturum/antiforgery", {
  credentials: "same-origin"
});
if (!tokenYaniti.ok) throw new Error("Oturum/token alınamadı.");
const csrf = await tokenYaniti.json();
const yanit = await fetch("/api/v1/randevular", {
  method: "POST", credentials: "same-origin",
  headers: { "Content-Type": "application/json", [csrf.headerName]: csrf.token },
  body: JSON.stringify(istek)
});
console.log(yanit.status, yanit.headers.get("Location"), await yanit.json());
```

### Gerçek API isteği ve yanıtı

18 Aralık 2026’da, izole 5086 ortamında Misket’in sahibi olan Üye hesabıyla aşağıdaki salt okunur istek gönderildi. Identity cookie değeri kayda alınmadı.

```http
GET /api/v1/hayvanlar/1 HTTP/1.1
Host: localhost:5086
Accept: application/json
```

Gerçek yanıt **HTTP 200**, `Content-Type: application/json; charset=utf-8`:

```json
{
  "id": 1,
  "ad": "Misket",
  "tur": "Kedi",
  "irk": "Tekir",
  "dogumTarihi": "2023-12-17",
  "kilo": 4.2
}
```

[Gerçek istek/yanıt kaydı](docs/kanitlar/api-gercek-istek-yanit.json). Aynı numaralı kayıt başka bir Üye oturumundan erişilebilir değildir; IDOR regresyonları farklı sahip kayıtlarını denetler. Aşağıdaki POST/listeler ise biçimi açıklayan temsili örneklerdir.


### JSON, filtreler ve sayfalama

JSON alanları camelCase'tir. Tarihler `yyyy-MM-dd`, saatler `HH:mm:ss`, audit zamanları UTC ofsetli ISO 8601 biçimindedir. Ücret alanları `decimal` TL, SQLite saklaması INTEGER kuruştur. `durum` adla döner: `OnayBekliyor`, `Onaylandi`, `Reddedildi`, `IptalEdildi`, `Tamamlandi`.

Örnek randevu POST gövdesi:

```json
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "randevuTarihi": "2030-06-03",
  "baslangicSaati": "09:00:00",
  "aciklama": "Temsili kontrol randevusu"
}
```

Hizmet süresi, ücret, oluşturan kullanıcı ve başlangıç durumu sunucuda belirlenir. Oluşturma ve durum geçişleri `IRandevuService` üzerinden mevcut transaction, yeniden uygunluk kontrolü ve SQLite tetikleyicilerini kullanır. API için ikinci bir saat/çakışma algoritması yoktur. Durum POST gövdesi `{ "islemNotu": "Temsili açıklama" }` veya `{}` olabilir; geçerli antiforgery başlığı yine gereklidir.

Sayfalanmış bir hayvan listesinin temsili JSON yanıtı:

```json
{
  "kayitlar": [
    {
      "id": 1, "ad": "Örnek Kedi", "tur": "Kedi", "irk": null,
      "dogumTarihi": "2023-05-10", "kilo": 4.2
    }
  ],
  "page": 1, "pageSize": 20, "toplamKayit": 1
}
```

Bu örnekler otomatik eklenen veya mevcut veritabanında bulunduğu iddia edilen kayıtlar değildir. Gerçek sonuçlar oturumun yetkili olduğu SQLite verilerinden gelir.

Liste uçlarında varsayılan `page=1`, `pageSize=20`, en yüksek `pageSize=100` uygulanır. Sıfır/negatif değer, 100'den büyük boyut ve taşan sayfa aralığı 400'dür. Yetki kısıtı önce SQL sorgusuna eklenir; ardından `Where`, `Count`, kararlı `OrderBy`/`ThenBy(Id)`, `Skip`/`Take` ve DTO `Select` çalışır. Okumalar `AsNoTracking` ve async sorgularla yapılır; hekim alt koleksiyonlarında sabit sayıda split query kullanılarak N+1 önlenir.

| Uç | Desteklenen filtreler |
| --- | --- |
| Veterinerler | `arama`, `uzmanlikId`, `hizmetId`, `aktif`, `page`, `pageSize` |
| Hayvanlar | `arama`, `tur`, `page`, `pageSize` |
| Aşı geçmişi | `baslangicTarihi`, `bitisTarihi`, `eskiTarihten`, `page`, `pageSize` |
| Muayene geçmişi | Aşı filtrelerine ek `veterinerId` |
| Randevular | `tarih`, `baslangicTarihi`, `bitisTarihi`, `hayvanId`, `veterinerId`, `hizmetId`, `durum`, `page`, `pageSize` |
| Admin raporları | `baslangicTarihi`, `bitisTarihi`, `veterinerId`, `hizmetId`, `page`, `pageSize` |

Randevu örneği: `/api/v1/randevular?page=1&pageSize=20&durum=Onaylandi`.

Her iki müsaitlik ucu da **`evcilHayvanId`, `hizmetId`, `tarih`** ister; genel `/randevular/uygun-saatler` ayrıca `veterinerId` ister. Hekim adresinde hekim kimliği URL'den alınır. Hayvan bağlamı, mevcut servisin klinik-hasta ve sahiplik kontrolü için gereklidir. Örnek: `/api/v1/veterinerler/1/musaitlik?evcilHayvanId=1&hizmetId=1&tarih=2030-06-03`. Boş bir günün sonucu 200 ve boş `baslangicSaatleri` olabilir; bu, hekim haftalık planının uygun slot olduğu anlamına gelmez.

### Raporlar ve HTTP kodları

Admin raporları gerçek SQLite kayıtlarında tarih filtresi, `GroupBy`, `Count` ve `Sum` kullanır. Randevu raporu beş durum sayısını, genel toplamı ve hekim başına dağılımı; hizmet raporu hizmet başına dağılımı verir. Grup listeleri de sayfalanır; sayfa boyutu genel rapor toplamını değiştirmez. Ters tarih aralığı 400, boş veri kümesi sıfır toplam ve boş liste döndürür.

Örnek rapor adresi: `/api/v1/raporlar/randevular?baslangicTarihi=2030-06-01&bitisTarihi=2030-06-30`. `tamamlananRandevularinKayitliUcretToplami`, yalnız tamamlanmış randevuların kayıt anındaki fiyat snapshot'larını toplar. **Tahsil edilmiş gelir değildir; ödeme sistemi yoktur.** SQL toplamı INTEGER kuruş üzerinden hesaplanır ve `decimal` TL'ye çevrilir. Gerçek SQLite testleri 1,11 + 2,22 = 3,33 ve büyük tutarları, ayrıca üretilen SQL'de INTEGER SUM kullanımını doğrular.

| Kod | Anlam |
| --- | --- |
| 200 | Başarılı liste/detay/müsaitlik/durum işlemi |
| 201 | Randevu oluşturuldu; Location detay adresini gösterir |
| 400 | DTO, tarih, parametre, bilinmeyen gövde alanı veya antiforgery hatası |
| 401 | Oturum yok |
| 403 | İşlem/rapor için rol yetkisi yok |
| 404 | Olmayan veya erişim kapsamı dışında kalan kayıt |
| 409 | Randevu çakışması veya geçersiz durum geçişi |

Hatalar `application/problem+json` içinde `ProblemDetails` veya alan hataları için `ValidationProblemDetails` döndürür. Beklenmeyen 500 hataları genel mesaj verir; stack trace, bağlantı veya ham veritabanı hatası API yanıtına eklenmez.

### OpenAPI ve test etme

`Microsoft.AspNetCore.OpenApi` 10.0.16 ile `/openapi/v1.json` belgesi yalnız **Development** ortamında ve oturum açmış kullanıcıya sunulur. Endpoint, DTO şemaları, durum kodları, cookie güvenliği ve yazma işlemlerindeki zorunlu `X-CSRF-TOKEN` başlığı belgelenir. MVC HTML action'ları belgeye alınmaz. Production'da belge rotası yoktur. Swagger UI eklenmedi; uygulamanın API uçları belgeden bağımsız çalışır. Dış dünyaya API dağıtımı yapılmadı.

HTTP testleri `WebApplicationFactory`, gerçek Identity cookie ve bağımsız SQLite dosyaları kullanır. API testlerini ayrı çalıştırmak için:

```sh
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --filter 'FullyQualifiedName~Api'
```

## MCP

MCP, bir istemcinin sunucudaki araçları isim, açıklama ve girdi şemasıyla keşfedip çağırmasını sağlayan protokoldür. REST API, kaynakları HTTP rotalarıyla sunar; MCP, istemciye keşfedilebilir araçlar sunar. MCP çağrılarını Inspector ile sınamak ücretli model aboneliği gerektirmez. İki giriş de aynı uygulama servislerini ve kullanıcı erişim kurallarını kullanır.

Resmî [C# MCP SDK](https://github.com/modelcontextprotocol/csharp-sdk) paketinin `ModelContextProtocol.AspNetCore` **2.4.1** sürümü, mevcut .NET 10 uygulamasında **Streamable HTTP** taşımasını kullanır. Endpoint `/mcp`; durum tutmayan çalışma biçiminde her isteğin kullanıcısı yeniden doğrulanır. Protokol sürümünü SDK yönetir; elle JSON-RPC veya sürüm taklidi yapılmaz.

Sunucu yalnız **Development** ortamında açıktır. Production'da MCP ve erişim oluşturma yolları HTTP/HTTPS için 404 verir. Gerçek uzak bağlantı loopback olmalı; Host yalnız `localhost`, `127.0.0.1` veya `::1` olabilir. Origin gönderen istemcilerde şema, host ve port uygulamanın origin'i ile tam eşleşmelidir. Başlıksız native istemci kabul edilir; farklı origin, proxy başlıkları ve DNS rebinding için yabancı host kabul edilmez. CORS açılmadı.

### Kullanıcıya özel bağlantı

1. Uygulamayı yukarıdaki `http` profiliyle çalıştırın; `http://localhost:5080/Hesap/Giris` üzerinden kendi Identity hesabınızla giriş yapın. Admin, Veteriner ve Üye kendi mevcut yetkileriyle bağlanabilir.
2. Aynı tarayıcı oturumunda `GET /api/v1/oturum/antiforgery` ile `token` ve `headerName` alın.
3. Aynı origin ve cookie ile `POST /api/v1/mcp/erisim` çağırın. JSON gövdesi `{}`; başlık, önceki yanıtın `headerName` alanı ve değer olarak `token` alanıdır. Kullanıcı veya rol alanı kabul edilmez. Yanıt `accessToken`, `tokenType`, `expiresAt`, `expiresInSeconds` ve `endpoint` alanlarını taşır; önbelleğe alınmaz.
4. Streamable HTTP destekleyen native MCP istemcisinde URL olarak `http://localhost:5080/mcp`, başlık olarak `Authorization: Bearer <accessToken>` kullanın. Erişim yalnız **5 dakika** geçerlidir; süresi dolunca aynı giriş ve antiforgery akışıyla yenisini alın.

Örneğin resmî SDK istemcisinde tokenı dosyaya yazmadan, yalnız süreç ortamından okumak için (temsili istemci kodu):

```csharp
using ModelContextProtocol.Client;

var token = Environment.GetEnvironmentVariable("VETSYSTEM_MCP_ACCESS_TOKEN")
    ?? throw new InvalidOperationException("Kişisel MCP erişimi gerekli.");
await using var transport = new HttpClientTransport(new HttpClientTransportOptions
{
    Endpoint = new Uri("http://localhost:5080/mcp"),
    TransportMode = HttpTransportMode.StreamableHttp,
    EnableStandaloneGetStream = false,
    AdditionalHeaders = new Dictionary<string, string>
    {
        ["Authorization"] = "Bearer " + token
    }
});
await using var client = await McpClient.CreateAsync(transport);
var tools = await client.ListToolsAsync();
var result = await client.CallToolAsync("veterinerleri_listele");
```

Bu Development erişimi OAuth sunucusu değildir. MVC cookie'si tek başına `/mcp` için yeterli değildir. Erişim verisi ASP.NET Core Data Protection ile korunur; sabit yönetici anahtarı yoktur. Her istekte kullanıcı, kilit durumu, SecurityStamp ve güncel roller Identity'den kontrol edilir. Parola/stamp değişimi eski erişimi geçersiz kılar; normal tarayıcı çıkışı ayrı Bearer erişimini anında iptal etmez, en geç beş dakikada sona erer. Tokenları URL, kaynak kodu, log veya paylaşılacak dosyalara koymayın. Başka origin'den çalışan tarayıcı Inspector bağlantısına CORS izni verilmez.

### Mevcut dört araç

| Araç | Girdi | Çıktı ve kapsam |
| --- | --- | --- |
| `veterinerleri_listele` | İsteğe bağlı `uzmanlikId`, `hizmetId`, `aktif`, `arama`, `page=1`, `pageSize=20` | Kullanıcının görebildiği veteriner DTO'ları, sayfa ve toplam kayıt; sayfa en fazla 100 kayıt, arama en fazla 160 karakter |
| `uygun_saatleri_getir` | `veterinerId`, `hizmetId`, `tarih` (`yyyy-MM-dd`), `evcilHayvanId` | Yetkili kayıt için Türkiye gününde çalışma aralıkları ve uygun başlangıç saatleri; REST ile aynı DTO ve `IRandevuService` hesabı |
| `asi_takvimi_getir` | `evcilHayvanId` **veya** `hayvanAdi`; isteğe bağlı `page=1`, `pageSize=20` | Yetkili hayvanın adı, sayfalı kayıtlı aşıları ve bugün/sonrasındaki en yakın kayıtlı sonraki doz; aynı ad varsa güvenli aday listesi |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId`, `randevuTarihi` (`yyyy-MM-dd`), `baslangicSaati` (`HH:mm`), isteğe bağlı `aciklama` (2000 karakter) | Üye veya Admin için gerçek SQLite kaydı ve `RandevuDto`; Veteriner oluşturamaz. Başlangıç durumu `OnayBekliyor`. **Veri yazar**, otomatik tekrar için uygun değildir |

Araçlar entity, parola, kullanıcı kimliği veya gereksiz iletişim alanları döndürmez. Üye başka sahibin hayvanını, Veteriner başka hekim veya yetkisiz klinik bağlamını seçerek veri okuyamaz. Yetkisiz ve olmayan nesneler aynı kontrollü 404 araç hatasını verir. Doğrulama hatası 400, doğrudan yetki hatası 403 olarak `isError=true` ve `hata: { kod, mesaj, alanlar }` içinde döner. HTTP kimlik hataları 401/403'tür; MVC giriş sayfasına yönlendirilmez. Başarılı sonuçlar `structuredContent` ve aynı verinin JSON metnini içerir.

Aşı adı seçimi, erişim kapsamındaki **tam adla** yapılır; boşluklar temizlenir, SQLite'ın mevcut harf duyarlılığı korunur. ID ile adı birlikte göndermeyin. Aynı adlı birden fazla yetkili hayvan varsa `durum: "SecimGerekli"`, yalnız ID/ad içeren en fazla 100 aday, toplam eşleşme ve devam bilgisi döner; sağlık geçmişi veya gelecek doz seçilmez. Kullanıcı ID ile seçer. Aşı geçmişi en fazla 100 kayıtlık sayfalara ayrılır; en yakın kayıtlı sonraki doz yalnız ilk sayfadan değil bütün yetkili kayıtlardan SQL ile seçilir. Veteriner için diğer kliniklerin aynı hayvana ait aşı kayıtları da gizlidir. Gelecek kayıt yoksa alan `null` olur; teşhis veya takvim tahmini üretilmez.

Yazma aracında kullanıcı, rol, ücret, süre, bitiş, durum ve onaylayan kişi parametresi yoktur. Ortak `IApiRandevuService` → `IRandevuService` akışı transaction içinde yetkiyi, aktifliği, çalışma saatlerini ve doluluğu yeniden kontrol eder; ücret ve süre snapshot'ı sunucudan kaydedilir. SQLite tetikleyicileri ve mevcut transaction, aynı saate eşzamanlı iki kaydın yazılmasını engeller. Çakışma `isError=true`, `hata.kod=409` ve güvenli açıklama döndürür. Yazma metadata'sı `readOnlyHint=false`, `idempotentHint=false`, `destructiveHint=false` şeklindedir. Kullanıcının onayından sonra çağırın. Yanıt kaybolduysa yeniden göndermeden mevcut randevuları kontrol edin; aynı etkin randevunun tekrarı çakışır, özel idempotency tablosu eklenmedi.

Cookie, MCP uç noktasında kabul edilmediğinden cookie ile örtük yazma yapılamaz. Cookie kullanan erişim üretme POST'u antiforgery ister; Bearer çağrıları da mevcut Host/Origin/IP ve güncel Identity denetimlerinden geçer.

### Girdi ve çıktı örnekleri

Aşağıdakiler kurgusal örneklerdir; ID ve tarihler gerçek yetkili kayıtlardan seçilmelidir. İstemci SDK'sına verilen araç adı ve argümanlar gösterilir; protokol mesajını SDK oluşturur.

```json
{"arac":"veterinerleri_listele","argumanlar":{"aktif":true,"pageSize":10}}
{"arac":"uygun_saatleri_getir","argumanlar":{"evcilHayvanId":1,"hizmetId":1,"veterinerId":1,"tarih":"2026-12-18"}}
{"arac":"asi_takvimi_getir","argumanlar":{"hayvanAdi":"Pamuk"}}
{"arac":"randevu_olustur","argumanlar":{"evcilHayvanId":1,"hizmetId":1,"veterinerId":1,"randevuTarihi":"2026-12-18","baslangicSaati":"09:00","aciklama":"Kontrol talebi"}}
```

Başarılı liste `kayitlar/page/pageSize/toplamKayit`, müsaitlik `tarih/calismaAraliklari/baslangicSaatleri/mesaj` alanlarını taşır. Aşı yanıtı `durum/hayvanAdi/asilar/enYakinGelecekDoz/bugun` ve ayrıştırma alanlarını içerir. Yazma yanıtı mevcut randevu DTO'sudur. Örnek yanıtların yalnız ilgili alanları:

```json
{"hayvanAdi":"Pamuk","asilar":{"kayitlar":[{"asiAdi":"Kayıtlı aşı","uygulamaTarihi":"2026-12-01","sonrakiDozTarihi":"2026-12-20"}]},"enYakinGelecekDoz":{"asiAdi":"Kayıtlı aşı","sonrakiDozTarihi":"2026-12-20"}}
{"id":6,"durum":"OnayBekliyor","baslangicSaati":"09:00:00","bitisSaati":"10:00:00","hizmetSuresiDakika":60,"hizmetUcreti":123.45}
{"hata":{"kod":409,"mesaj":"Seçilen saat aralığı artık uygun değil."}}
```

### MCP Inspector ve gerçek istemci kanıtı

İzole Development sunucusu `http://localhost:5086/mcp` üzerinde resmî **MCP Inspector CLI 2.19.0** kullanılmıştır. Aşağıdaki gerçek Terminal görüntüsü **dört araç keşfini ve üç salt okunur araç çağrısını** gösterir: hekim listesi, Misket’in iki aşı kaydı ve 19 Aralık 2026 için uygun saatler. Bu görüntü Inspector Web UI veya Gemini model yanıtı değildir.

![Gerçek MCP Inspector CLI: dört araç keşfi ve üç canlı okuma çağrısı](docs/screenshots/23-mcp-inspector-canli-cagrilar.png)

Yazma aracının önceki gerçek çağrıları, resmî C# MCP SDK 2.4.1 ve Inspector CLI ile ayrı demo veritabanında doğrulanmıştır. Inspector’ın `randevu_olustur` çağrısı #8 numaralı `OnayBekliyor` kaydı oluşturmuştur. [Gerçek argümanlar, yanıtlar ve bağımsız SQLite teyidi](docs/kanitlar/mcp-gercek-cagrilar.json) ile [canlı Terminal metni](docs/kanitlar/mcp-inspector-terminal.txt) korunur. Bu JSON/metin kayıtları ekran görüntüsü olarak sunulmaz; yukarıdaki görüntüde yazma çağrısı yapılmamıştır.

Stateless sunucu için Inspector istemcisinde **`suppressNotificationStream: true`** kullanılır. Bu ayar, sunucunun sunmadığı bağımsız bildirim GET’ini kapatır; araç POST’ları, Bearer/Host/Origin/IP ve kullanıcı yetkileri aynı kalır. [Token içermeyen istemci yapılandırması](docs/kanitlar/inspector-stateless.config.json) mevcuttur; gerçek Bearer yalnız istemci belleğinde tutulur. MCP saat şeması da ofsetsiz yerel `TimeOnly` değerleriyle uyumludur; saatlere sahte UTC ofseti eklenmez.

MCP regresyonlarını ayrı çalıştırma komutu:

```sh
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --filter 'FullyQualifiedName~Mcp'
```

### MCP Canlı Sunum İstemcisi

[MCP sunum istemcisi](tools/McpDemo/README.md), çalışan izole `http://localhost:5086/mcp` Development sunucusundan sonuçları kısa Türkçe açıklamalarla gösterir. .NET 10 SDK ve mevcut güvenli Development demo giriş ayarı gerekir. Proje kökünde çalıştırın:

```bash
/bin/zsh tools/McpDemo/run.command
```

Resmî C# MCP SDK **2.4.1** üzerinden gerçek `tools/list` ve `tools/call` çağrıları yapılır:

- `veterinerleri_listele`: Erişilebilir aktif hekimlerin isimlerini gösterir.
- `asi_takvimi_getir`: Misket'in kayıtlı aşılarını, uygulama ve sonraki doz tarihlerini gösterir. Yetkili kayıt bulunamazsa bunu açıklar.
- `uygun_saatleri_getir`: Canlı veriden seçilen hekim ve hizmet için Türkiye saatine göre yarından başlayarak en çok 14 gün içinde ilk uygun günü bulur; ilk 10 gerçek başlangıç saatini gösterir.

Dördüncü araç `randevu_olustur` keşfedilir; veri yazdığı için sunum istemcisinde çağrılmaz. Sonuçlar veritabanındaki güncel kayıtlara ve giriş yapılan kullanıcının yetkilerine bağlıdır; sabit yanıt kullanılmaz. Mevcut Identity, antiforgery ve kişisel Bearer doğrulaması korunur; parola/token ekrana veya dosyaya yazılmaz.

Bu istemci üç hazır soruyu gerçek MCP araçlarıyla sorgulayan bir terminal uygulamasıdır. **Sonuçlar gerçek MCP çağrılarından gelir; LLM (büyük dil modeli) tarafından üretilmiş yanıtlar değildir.** Aşağıdaki gerçek Terminal görüntüsü dört araç keşfini ve üç okuma sonucunu gösterir. Yukarıdaki Inspector görüntüsü de ayrı istemcinin teknik kanıtı olarak korunur.

![MCP canlı sunum istemcisi: dört araç keşfi ve üç gerçek okuma sonucu](docs/screenshots/24-mcp-canli-sunum.png)

### Gemini ile MCP Kullanımı

Yerel resmî **Gemini CLI 0.74.0** ile izole sunucuya MCP bağlantısı ve dört araç keşfi doğrulanmıştır. İstemci çekirdeğinden hekim listesi, kayıtlı aşı takvimi ve uygun saatler gerçekten okunmuştur. **Gemini modelinden başarılı doğal dil yanıtı henüz doğrulanmamıştır.** Model erişimi/kota/hizmet hatası denemeleri, çalışan AI cevabı veya ekran kanıtı olarak sunulmaz.

Kişisel beş dakikalık Bearer süreç ortamından aktarılır; sunucu ayarında yalnız `Bearer ${VETSYSTEM_MCP_BEARER}` yer tutucusu kullanılır. Gerçek anahtar/token kaynak koduna veya paylaşılacak dosyaya yazılmaz. `trust: false` ve yazma aracı için kullanıcı onayı korunur. MCP Inspector’ın başarılı çağrıları bu model sınırlamasından bağımsızdır; ödev test istemcisi olarak Inspector’ı kabul eder.

## Test ve kalite

Son teslim denetimi mevcut kaynaklar üzerinden 18 Aralık 2026’da yeniden çalıştırılmıştır. Sonuçlar aşağıda tek güncel koşum olarak verilir; testler bağımsız SQLite veritabanları kullanır.

| Kontrol | Sonuç |
| --- | --- |
| Ana proje restore ve build | Başarılı; build 0 hata / 0 uyarı |
| Ana proje .NET testleri | **968/968**; önceki 958 vaka yeni rol kuralına uyarlanarak korunuyor; randevu oluşturma rol sınırı için 10 HTTP/servis/API regresyon vakası eklendi |
| Ana proje JavaScript testleri | **21/21**; 11 uygun saat API + 10 menü/hizmet özeti davranış testi |
| NuGet güvenlik denetimi | Uygulama ve test projesinde doğrudan/transitif denetimler temiz; NU1902/NU1903 yok |
| Asıl SQLite | 23 tablonun verileri ve şeması korunmuş; `integrity_check=ok`, FK ihlali 0 |
| Temiz SQLite kurulumu | 7 migration uygulandı; 7 tetikleyici ve şema asıl DB ile aynı |
| EF model farkı | Bekleyen model değişikliği yok |
| Gerçek Kestrel smoke | Kayıt, Identity oturumu, MVC/API, yetki ve antiforgery başarılı |
| Development MCP smoke | Bearer ile initialize ve dört araç keşfi başarılı |
| Production MCP | `/mcp` ve erişim üretme yolu 404; dışarı açılmadı |
| Gerçek ekran kanıtları | 23 sağlanan PNG açıldı; 21 güvenli dosya yayın kapsamına uygun, 12 tanesi bu raporda gösteriliyor |
| Responsive/klavye kabulü | Otomatik gerçek tarayıcı, mobil ve erişilebilirlik kabulü tamamlandı sayılmıyor |

Otomatik kapsam; sahip/hayvan, klinik/hizmet, veteriner/uzmanlık/plan CRUD; istemci-sunucu validation sözleşmeleri; Identity kayıt/giriş/kilitlenme/cookie; Admin/Veteriner/Üye sınırları; URL ve form kimliğiyle IDOR girişimleri; antiforgery; sağlık dosyası kapsamı; randevu uygunluk, süre/ücret snapshot, durum geçişleri, Edit/Delete ve eşzamanlı rezervasyonları içerir. Testler bağımsız gerçek SQLite veritabanları kullanır; kişisel uygulama veritabanına test kaydı yazılmaz.

REST API kapsamı DTO gizliliği, rol/kayıt kapsamından sonra filtreleme ve sayfalama, LINQ/SQL raporları ve **200/201/400/401/403/404/409** sonuçlarını kapsar. MCP testleri resmî SDK ile dört aracı, beş dakikalık erişimi, güncel Identity/stamp/rol denetimlerini, Host/Origin/IP kurallarını, veri sahipliğini ve aynı slota iki istemcinin yarışını kontrol eder. Inspector CLI gerçek çağrıları ayrıca tamamlandı; arayüz/görsel kabulü yapıldığı iddia edilmez.

17 Aralık’taki önceki temiz kurulum kontrolü, herkese açık deponun `9152c3a3393594c27ae0357d63b4f57b9d124aa9` (12B) sürümü ayrı klasöre clone edilerek yapıldı. Bu eski kurulum kontrolü, güncel 968 testlik sürümün temiz clone doğrulaması değildir. Asıl veritabanı ve User Secrets kopyalanmadı. Boş SQLite şeması gerçek migration'larla oluştu; yeni kurgusal Üye hesabıyla gerçek HTTP akışı çalıştı. Eski üçüncü ve dördüncü migration'ın `PRAGMA foreign_keys` transaction uyarıları görüldü; işlem tamamlandı, son FK/bütünlük kontrolü temizdi ve eski migration kaynakları değiştirilmedi. Bu, aynı macOS arm64 ortamındaki temiz kurulum kanıtıdır; başka işletim sistemleri veya public dağıtım kabulü değildir.

Testleri çalıştırmak için:

```sh
dotnet restore Vetsystem.csproj
dotnet restore tests/Vetsystem.Tests/Vetsystem.Tests.csproj
dotnet build Vetsystem.csproj --no-restore
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
node --test tests/Vetsystem.Tests/Frontend/*.test.cjs
dotnet list Vetsystem.csproj package --vulnerable --include-transitive
dotnet list tests/Vetsystem.Tests/Vetsystem.Tests.csproj package --vulnerable --include-transitive
dotnet ef migrations has-pending-model-changes --project Vetsystem.csproj --no-build
```

Bu makinedeki test host yapılandırma yenileme döngüsünü önlemek için tam test koşumunda yalnız o sürece `DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false` verildi. Aynı sorunla karşılaşılırsa:

```sh
DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
```

Bu geçici test ayarı Production yapılandırmasını, uygulama güvenliğini veya test paralelliğini değiştirmez.

## Sınırlılıklar ve teslim durumu

- Gerçek masaüstü Chrome ve MCP Inspector CLI görüntüleri rapora eklenmiştir. Görüntü incelemesi; 375/400/768/1280/1440 px etkileşim, klavye/odak, ekran okuyucu, %200 zoom ve reduced motion kabulünün yerine geçmez. Bu kontrollerin tamamlandığı iddia edilmez.
- Yeni randevu görüntüsünde form henüz doldurulmamıştır. Gerçek uygun saatler Inspector görüntüsünde vardır; dolu formda saat seçimini gösteren ek görsel henüz yoktur.
- Gemini’nin MCP bağlantısı çalışır; modelin Türkçe doğal dil cevabı doğrulanmamıştır. MCP araçlarının gerçek istemci çağrıları ayrıca kanıtlanmıştır.
- Hayvan fotoğrafı yükleme, e-posta doğrulama/gönderimi, ödeme/tahsilat, tarihe özel hekim izinleri ve gece yarısını aşan vardiyalar uygulanmamıştır. Ücret raporu tahsil edilmiş gelir değildir.
- API’nin mevcut okuma/rapor/randevu uçları belgelenmiştir; hayvan ve sağlık CRUD ile randevu Edit/Delete işlemleri MVC’dedir. Uygulanmamış PUT/PATCH/DELETE uçları gösterilmez. MCP yalnız yerel Development ortamındadır; public deployment yapılmamıştır.
