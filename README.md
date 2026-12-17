# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. Klinik, hizmet, veteriner, haftalık çalışma planı ve sağlık kayıtları SQLite üzerinde yönetiliyor. ASP.NET Core Identity ile kayıt, giriş, çıkış, hesap profili ve Admin/Veteriner/Üye yetkilendirmesi bulunuyor. Randevular hizmet süresi, klinik ve hekim saatleri ile mevcut doluluk dikkate alınarak oluşturuluyor; yetkili hekim veya Admin tarafından onaylanıp tamamlanabiliyor. Geçmişten girilmiş muayene notlarının yanında tamamlanan randevuya bağlı muayene notu da tutuluyor. Aynı uygulamadaki REST API, yetki kapsamına göre veteriner, hayvan, sağlık geçmişi, randevu ve raporları JSON olarak sunuyor. Development ortamındaki MCP sunucusu, aynı servislerden veteriner, uygun saat ve kayıtlı aşı takvimini okuyor; yetkili kullanıcı adına gerçek randevu oluşturuyor.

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
- Tek kliniğin iletişim bilgileri, randevu kabulü için aktif/pasif durumu ve haftanın yedi günü için çalışma saatleri görüntülenip düzenlenebiliyor.
- Hizmetler eklenebiliyor, listelenebiliyor, adla aranabiliyor, düzenlenebiliyor ve onayla silinebiliyor. Aktif/pasif durumu form üzerinden değiştiriliyor.
- Klinik ve hizmet kuralları ortak `IKlinikYonetimService` / `KlinikYonetimService` katmanında uygulanıyor.
- Veteriner hekimler eklenebiliyor, listelenebiliyor, düzenlenebiliyor ve güvenli silme onayıyla yönetilebiliyor. Aktif/pasif durumu formdan değiştiriliyor; ad, soyad veya uzmanlıkla arama yapılabiliyor.
- Uzmanlık tanımları ayrı tabloda tutuluyor. Bir hekime birden fazla uzmanlık ve kliniğine ait birden fazla hizmet atanabiliyor; atamalar kaldırılabiliyor.
- Hekimler için aynı gün içinde birden fazla haftalık saat aralığı tanımlanabiliyor. Çakışma, kapalı gün ve klinik saatlerinin dışına çıkma engelleniyor.
- Klinik saatleri, kayıtlı hekim planlarıyla çelişecek şekilde daraltılamıyor veya kapatılamıyor.
- Hekim, atama ve müsaitlik kuralları `IVeterinerYonetimService` / `VeterinerYonetimService` içinde uygulanıyor. Hizmet sunan aktif hekim ve haftalık plan sorguları, randevu servisindeki gerçek boş saat hesabından ayrı tutuluyor.
- Identity kullanıcı/rol tabloları ve isteğe bağlı hesap-profil bağlantıları mevcut kayıtların sayısal kimlikleri korunarak eklendi.
- Yeni kayıt yalnız Üye rolü atıyor. Kullanıcı, rol veya hesap bağlantısını forma ek alan göndererek seçemiyor; yeni sahip profili sunucunun belirlediği kullanıcıya bağlanıyor.
- Giriş, POST ile çıkış, hesap profili ve erişim engellendi ekranları hazırlandı. Menü ve işlem bağlantıları kullanıcının rolüne göre gösteriliyor.
- Controller yetkilerinin yanında ortak servis arayüzleri de rol ve kayıt sahipliği denetimi yapıyor. Üye kendi sahip/hayvan kayıtlarını ve kendi hayvanının sağlık geçmişini kullanıyor; Veteriner kendi hekim/plan kayıtlarına ve yetkili olduğu klinik hasta dosyalarına erişiyor.
- Admin için kullanıcı listesi, rol değiştirme ve mevcut sahip/hekim kaydını hesaba bağlama ekranları eklendi. Başka hesaba bağlı profil doğrudan alınamıyor; kendi Admin yetkisini ve son Admin yetkisini kaldırma engelleniyor.
- Hayvanın hangi klinikte hasta dosyası bulunduğunu belirleyen bağlantılar Admin tarafından kuruluyor. Eski veya yeni hayvanlar otomatik olarak bir kliniğe bağlanmıyor.
- Aşı adı, uygulama tarihi, isteğe bağlı sonraki doz ve açıklama kaydediliyor. Hayvan filtresi, tarih sıralaması ve önümüzdeki 30 gün içinde girilmiş sonraki doz tarihlerini gösteren filtre mevcut.
- Geçmiş muayene tarihi, hekim, başvuru nedeni, gözlem, tanı ve öneri notları ayrı kayıtta tutuluyor. Muayene listesi hayvana ve hekime göre filtrelenebiliyor.
- Aşı ve muayene için detay, ekleme, düzenleme ve Admin silme onayı ekranları bulunuyor. Hayvan detayında aynı hayvanın iki geçmişi kronolojik gösteriliyor.
- Sağlık servisleri rolü, hayvan sahipliğini, hekim-klinik bağını ve kaydı oluşturan kişiyi sunucuda denetliyor. Üye klinik notları değiştiremiyor; Veteriner başka hekim adına yetkisiz muayene yazamıyor.
- Randevu oluşturma formu hayvan, hizmet, hekim, tarih ve uygun saat sırasıyla kullanılıyor. Tarih, hekim ve duruma göre liste filtreleri mevcut.
- `IRandevuService` / `RandevuService`, hizmetin tamamının tek hekim çalışma aralığına ve klinik saatlerine sığmasını kontrol ediyor. Gösterilen saatler kayıt anında yeniden doğrulanıyor.
- Yeni randevu onay bekliyor durumunda açılıyor; onay, red, iptal ve tamamlama ayrı onay formlarıyla yapılıyor. İptal/red işlemleri kaydı koruyor; kalıcı silme ayrı bir Admin işlemidir.
- Gelecekteki, onay bekleyen ve muayeneye bağlı olmayan randevu yetki kapsamında düzenlenebiliyor. Rezervasyon değişirse güncel hizmet ücreti/süresi uygulanıyor; yalnız açıklama değişirse önceki değerler korunuyor. Eski form ve çakışan eşzamanlı işlemler reddediliyor.
- Admin yalnız iptal edilmiş/reddedilmiş ve muayeneye bağlı olmayan randevuyu onay formuyla kalıcı silebiliyor; hasta dosyası ve sağlık geçmişi korunuyor. Oluşturma sayfası uygun saatleri mevcut REST API'den `fetch` ile okuyor; JavaScript kapalıyken Razor GET akışı devam ediyor.
- Randevunun hizmet süresi ve ücreti oluşturulduğu andaki değerleriyle saklanıyor; sonraki hizmet değişiklikleri eski randevuyu yeniden fiyatlandırmıyor.
- Bekleyen veya onaylı randevuyla çelişen klinik/hekim/hizmet pasifleştirme, saat daraltma ve hizmet atamasını kaldırma işlemleri engelleniyor.
- Tamamlanan randevuya tek muayene kaydı bağlanabiliyor. Hayvan, klinik, hekim ve muayene tarihi formdan seçilmeden randevudan alınıyor.
- `/api/v1` altında DTO, filtreleme, sayfalama, randevu işlemleri ve Admin raporları bulunuyor. API ve MVC aynı randevu kurallarını, erişim yardımcılarını ve SQLite veritabanını kullanıyor.
- Yerel Development ortamındaki `/mcp`, resmî C# SDK ile üç okuma aracı ve gerçek randevu oluşturan bir yazma aracı sunuyor. Araçlar mevcut Identity kullanıcısının rol ve kayıt kapsamını koruyarak uygulama servislerini doğrudan kullanıyor.
- Quiet Motion arayüzü; rolüne uygun üst menü, ortak renk/yazı/boşluk değerleri, okunabilir tablolar ve tutarlı formlar kullanıyor. Başlıklar, durum etiketleri, görünür odak ve azaltılmış hareket desteği ortaklaştırıldı.
- Formlarda zorunlu alan işareti ve alan-hata ilişkileri Razor yardımcılarıyla üretiliyor. Randevu adımları ile seçilen hizmetin süre/ücreti açıkça gösteriliyor; mevcut API, JavaScript kapalı Razor ve antiforgery akışları korunuyor.

`/Klinik/Ornek` sayfasındaki kayıtlar hâlâ her istekte yeniden hazırlanır ve veritabanından okunmaz. Yönetim, sağlık geçmişi ve randevu ekranlarındaki gerçek kayıtlar veritabanından okunur. Denemelerde yalnızca kurgusal kayıtlar kullanılır; örnek hasta, hekim, uzmanlık, sağlık geçmişi veya randevu otomatik eklenmez.

Yönetim ekranları `Production` dahil kimlik ve yetki kontrolüyle çalışır. Ana sayfa, örnek hasta sayfası, kayıt/giriş ve statik dosyalar herkese açıktır; diğer işlemler giriş gerektirir. Yetkisiz rol, erişim engellendi ekranına yönlendirilir. Kullanıcının rolü o bölüme girebildiği halde istenen kayıt kendisine ait değilse HTTP 404 döner. Menüde bir bağlantının gizlenmesi tek güvenlik kontrolü değildir.

Planlananlar:

- Gerçek tarayıcı/mobil kontroller, ekran görüntüleri ve son teslim kontrolleri.

## Teknolojiler

Şu anda .NET 10, ASP.NET Core MVC, C#, Razor, Bootstrap 5.3.3, SQLite ve Entity Framework Core 10.0.16 kullanılıyor. Bootstrap dosyaları proje içinde bulunuyor; sayfalar için CDN bağlantısı gerekmiyor. Sürüm takibi Git ile yapılıyor. `global.json`, SDK 10.0.404 sürümünü veya aynı özellik bandındaki uygun daha yeni bir yamayı seçiyor.

Veritabanı paketleri `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` ve `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.16 sürümündedir. Migration aracı `dotnet-ef` 10.0.16, kökteki `dotnet-tools.json` ile projeye özeldir. OpenAPI belgesi için resmî `Microsoft.AspNetCore.OpenApi` 10.0.16 kullanılır; Swagger UI eklenmedi. Otomatik testlerde xUnit ve gerçek cookie akışını çalıştıran `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 kullanılır.

Identity paketlerinin 10.0.16 yaması, [GHSA-47j5-f64q-w7xc](https://github.com/advisories/GHSA-47j5-f64q-w7xc) ve [GHSA-fq9x-gv3c-8fxr](https://github.com/advisories/GHSA-fq9x-gv3c-8fxr) duyurularındaki hizmet engelleme açıklarını giderir. NuGet paketlerini güncellemek makinede kurulu ASP.NET Core Runtime'ı güncellemez; uygulamayı çalıştıran ortamda da 10.0.16 veya daha yeni bir .NET 10 güvenlik yaması kullanılmalıdır.

## Kurulum ve çalıştırma

[Resmî .NET 10 indirme sayfasındaki](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) SDK 10.0.405, .NET ve ASP.NET Core Runtime 10.0.16'yı birlikte içerir ve bu güvenlik güncellemesi için önerilir. SDK'nın `global.json` içindeki arama yollarından seçilebildiği, uygulamanın da güncel runtime ile çalıştığı doğrulanmalıdır. `Vetsystem.csproj` dosyasının bulunduğu kök klasörde:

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

Randevu için klinik aktif, hizmet aktif ve seçilen hekime atanmış, hekim de aktif olmalıdır. Hayvanın ilgili klinikte Admin tarafından açılmış hasta dosyası bulunmalıdır. Üye yalnız kendi hayvanını, Veteriner yalnız kendi aktif hekim kimliğini kullanır. Oluşturma formunda hayvan → hizmet → veteriner → tarih seçildikten sonra uygun saatler yenilenir; boş saat yoksa Türkçe açıklama gösterilir. Kaydetme sırasında seçilen saatin hâlâ uygun olması gerekir.

Randevu ekranlarında kullanılan adresler:

| Adres | Açıklama |
| --- | --- |
| `/Randevular` | Yetki kapsamındaki randevular; tarih, veteriner ve durum filtreleri |
| `/Randevular/Create` | Hayvan, hizmet, hekim, tarih ve uygun saatle yeni talep |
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

### Migration işlemleri

Migration kaynakları sırasıyla `InitialCreate`, `AddClinicAndServices`, `AddVeterinarianManagement`, `AddIdentityAndAccountLinks`, `AddHealthRecordsAndClinicPatients`, `AddAppointmentSchedulingAndExamLinks` ve `EnablePendingAppointmentEditing` adlarını kullanır. Depoyu indirdikten sonra mevcut migration'ları yeniden oluşturmak gerekmez; `database update` komutu yeterlidir. Model geliştirilirken yeni migration oluşturma ve durum kontrolü komutları şöyledir:

```sh
dotnet ef migrations add AddAppointmentSchedulingAndExamLinks --project Vetsystem.csproj --output-dir Data/Migrations
dotnet ef migrations list --project Vetsystem.csproj
dotnet ef database update --project Vetsystem.csproj
dotnet ef migrations has-pending-model-changes --project Vetsystem.csproj
```

`migrations add`, model değişikliğini C# kaynak dosyalarına dönüştürür. `database update`, bu dosyalardaki uygulanmamış değişiklikleri veritabanına işler. Uygulama başlangıcında otomatik migration çalıştırılmaz. Komutlar proje kökünden çalıştırılır; bağlantı `appsettings.json` içindeki `DefaultConnection` ayarından okunur. `vetsystem.db` yerel olarak oluşur, depoya eklenmez. Migration kaynakları ise paylaşılır.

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
    EvcilHayvanlar ||--o{ KlinikHastaKayitlari : "hasta dosyasi"
    Klinikler ||--o{ KlinikHastaKayitlari : "kayitli hasta"
    EvcilHayvanlar ||--o{ AsiKayitlari : "asi gecmisi"
    EvcilHayvanlar ||--o{ MuayeneKayitlari : "muayene gecmisi"
    KlinikHastaKayitlari ||--o{ AsiKayitlari : "klinik kapsaminda"
    KlinikHastaKayitlari ||--o{ MuayeneKayitlari : "klinik kapsaminda"
    Veterinerler ||--o{ MuayeneKayitlari : "muayene eden hekim"
    AspNetUsers ||--o{ KlinikHastaKayitlari : "bagi olusturan"
    AspNetUsers ||--o{ AsiKayitlari : "kaydi olusturan"
    AspNetUsers ||--o{ MuayeneKayitlari : "kaydi olusturan"
    KlinikHastaKayitlari ||--o{ Randevular : "klinik hastasi"
    Veterinerler ||--o{ Randevular : "atanan hekim"
    Hizmetler ||--o{ Randevular : "secilen hizmet"
    AspNetUsers ||--o{ Randevular : "talebi olusturan"
    Randevular o|--o| MuayeneKayitlari : "tamamlanan randevu notu"
```

Bir sahibin sıfır veya daha fazla evcil hayvanı olabilir. Her evcil hayvanın bir sahibi olmalıdır. `EvcilHayvanlar.HayvanSahibiId`, `HayvanSahipleri.Id` alanına bağlanır ve indekslidir. `Restrict` nedeniyle hayvanı bulunan bir sahip doğrudan silinemez; hayvan kayıtları kendiliğinden silinmez.

Ad, soyad, telefon ve hayvan türü zorunludur. E-posta, ırk ve doğum tarihi bilinmiyorsa boş bırakılabilir. Ad/soyad ve ırk en fazla 80, tür 50, telefon 20, e-posta 254 karakterdir. Doğum tarihi gelecekte olamaz. Kilo 0,01–1000 kg aralığındadır ve SQLite `REAL` türünde tutulur; doğum tarihi C# tarafında `DateOnly?`, SQLite tarafında `TEXT` türündedir.

Data Annotations ve `IValidatableObject`, uygulama doğrulaması içindir; EF Core `SaveChanges` bunları kendiliğinden çalıştırmaz. Form ViewModel'leri MVC tarafından doğrulanır; servis katmanı da kendisine gelen girdileri kayıttan önce doğrular. Böylece gelecekte MVC dışından çağrıldığında da iş kuralları korunur. SQLite'ta uzunluk bilgisi tek başına karakter sınırını zorlamaz. Veritabanı tarafında PK, FK, zorunlu sütunlar ve kilo için ayrıca `CHECK` kuralı bulunur.

### Klinik, çalışma saatleri ve hizmetler

Klinik bilgileri ekranında ilk kayıt ve sonraki düzenlemeler aynı klinik üzerinde yapılır; bu ekran çoklu klinik oluşturma/yönetim arayüzü değildir. Admin aynı formda kliniğin randevu kabulü için aktifliğini yönetir. Yeni alan mevcut kliniklerde varsayılan olarak aktiftir. İlişkilerde `KlinikId` korunur. Sağlık dosyası bağlantı formu mevcut klinik kayıtlarından seçim yapar; hekim ve hasta erişimi daima bu kimliğe göre sınırlandırılır.

Her klinik için gün tekildir: `(KlinikId, Gun)` üzerinde benzersiz indeks vardır. Form haftanın yedi gününü birer kez ister. Kapalı günün saatleri boş saklanır. Açık günün açılış ve kapanış saati zorunludur; kapanış açılıştan sonra olmalıdır. Saatler dakika hassasiyetindedir; gece yarısını aşan vardiya yoktur. İlişki, gün ve saat kuralları SQLite kısıtlarıyla da desteklenir.

Hizmet süresi 1–1440 dakika, ücret 0–1.000.000 TL aralığındadır. Ücret en fazla iki ondalık basamak içerebilir. C# tarafında `decimal` kullanılır; EF Core değer dönüşümüyle SQLite'ta `UcretKurus` adlı `INTEGER` sütununda saklanır. Örneğin 1250,75 TL, veritabanında 125075 kuruştur. Böylece para için `double` kullanılmaz. Dönüşümün tamlığı SQLite testleriyle doğrulandı. Bu alanlar için istemci ve sunucu doğrulaması bulunur.

Her hizmet bir kliniğe bağlıdır. Klinik ilişkileri `Restrict` kullanır; bağlı hizmetler ve çalışma saatleri kendiliğinden silinmez. Klinik silme ekranı yoktur. Pasif hizmetler yönetim listesinde kalır, yeni randevuda seçilemez. Bekleyen veya onaylı randevusu bulunan klinik, hizmet veya hekim pasifleştirilemez. Bu randevuları dışarıda bırakacak saat değişikliği veya gerekli hizmet atamasını kaldırma işlemi de reddedilir; önce ilgili randevular yönetilmelidir.

### Aşı kayıtları, muayene geçmişi ve klinik hasta dosyası

Bir hayvanın birden fazla aşı ve muayene kaydı olabilir. `EvcilHayvanId` gerçek hayvana bağlanır. Sağlık kaydındaki `(EvcilHayvanId, KlinikId)` çifti ayrıca `KlinikHastaKayitlari` birleşik anahtarına Foreign Key ile bağlanır. Böylece hayvanın dosyası bulunmayan bir klinik adına kayıt yazılamaz. Muayenedeki `(VeterinerId, KlinikId)` çifti de hekimin aynı kliniğe ait birleşik anahtarına bağlanır; başka kliniğin hekimiyle muayene kaydı veritabanı düzeyinde reddedilir. Aynı hayvan-klinik bağlantısı iki kez oluşturulamaz. Bağlantıyı yalnız Admin ekleyebilir veya boşsa ayırabilir; sağlık ya da randevu geçmişi bulunan bağ ayrılamaz. `Restrict`, bağlı kayıtların kendiliğinden silinmesini engeller.

Aşı adı zorunlu ve en fazla 120 karakterdir; açıklama isteğe bağlı ve en fazla 2000 karakterdir. Uygulama ve muayene tarihleri `DateOnly` ile tutulur; boş/default veya gelecekteki tarih kabul edilmez. Bugün hesabı `TimeProvider` üzerinden Europe/Istanbul saatine göre yapılır. Sonraki doz tarihi isteğe bağlıdır ve uygulama tarihinden önce olamaz. Bu tarih Admin veya yetkili Veteriner tarafından girilir; uygulama tıbbi bir sonraki doz tarihi hesaplamaz. Yaklaşanlar filtresi yalnız girilmiş sonraki dozun bugün ile 30 gün sonrası arasında olup olmadığını kontrol eder.

Muayenenin başvuru nedeni zorunlu ve en fazla 1000 karakterdir. Klinik gözlem en fazla 4000, tanı notu en fazla 2000, tedavi/öneri notu en fazla 4000 karakterdir; bu üç alan isteğe bağlıdır. Admin tarihsel kayıt için aynı kliniğe bağlı pasif bir hekimi de seçebilir. Veteriner kendi hesabına bağlı aktif hekim üzerinden kayıt yapar; başka hekim kimliğini forma göndererek onun adına muayene oluşturamaz.

Elle girilmiş eski muayeneler `Kaynak = GecmisKayit` ve `RandevuId = null` olarak korunur. Randevudan oluşturulan muayene `Kaynak = Randevu` kullanır ve yalnız `Tamamlandi` durumundaki randevuya bağlanabilir. Kaynak ve bağlantı formdan serbestçe alınmaz. Hayvan, klinik, veteriner ve muayene tarihi randevudan sunucuda kopyalanır. `(RandevuId, EvcilHayvanId, KlinikId, VeterinerId, MuayeneTarihi)` bileşik Foreign Key'i aynı randevunun kimliklerini ve tarihini zorlar. Null olmayan `RandevuId` benzersiz olduğu için aynı randevuya ikinci muayene eklenemez. Bağlı muayene düzenlenirken hekim ve tarih değiştirilemez.

Kaydı oluşturan kullanıcı kimliği ve UTC oluşturulma zamanı servis tarafından atanır. Form bunları seçemez; düzenleme mevcut kullanıcı bilgisini, hayvanı, kliniği veya kayıt kaynağını değiştirmez. Üye sağlık geçmişinde yetkili kullanıcıya ait giriş adını görmez. Sağlık kayıtları hayvan/tarih ve klinik/tarih, muayeneler ayrıca hekim/tarih indeksleriyle sorgulanır; sonraki doz indeksi yaklaşan tarih filtresini destekler.

`IAsiKaydiService`, `IMuayeneKaydiService`, `IKlinikHastaService` ve `IRandevuService`, aynı yetki ve doğrulama kurallarını gelecekte farklı giriş noktalarında kullanmak için tanımlandı. SQL sorguları kullanıcının yetkisine göre daraltılır; yazma izni kontrolü ve değişiklik aynı SQLite transaction'ında yürütülür. Liste/detay için güvenli DTO'lar döner; Identity parola veya token alanları ekranlara taşınmaz.

### Randevu, uygun saat ve durumlar

`Randevu`, bir hayvanın belirli klinikte, hizmet ve veterinere bağlı zaman rezervasyonudur. Tarih `DateOnly`, başlangıç ve bitiş `TimeOnly` ile tutulur. Bu değerler Europe/Istanbul yerel saatidir; oluşturulma, onay/red ve son işlem zamanları UTC `DateTimeOffset` değerleridir. Bugün ve şu an hesabı ortak `IKlinikTakvimi` üzerinden yapılır; sunucunun bulunduğu saat dilimi esas alınmaz. Başlangıç tam dakika olmalı ve şu andan ileride olmalıdır. Gece yarısını aşan randevu desteklenmez.

Formdan hizmet süresi, ücret, bitiş, durum, klinik veya oluşturucu kullanıcı seçilmez. `RandevuService`, hizmeti veritabanından yükler; kliniği hizmetten, süreyi ve ücreti o andaki hizmet kaydından alır. Bitişi başlangıca hizmet süresini ekleyerek hesaplar. `HizmetSuresiDakika` ve `HizmetUcreti` ayrı saklandığı için hizmet fiyatı veya süresi daha sonra değişse de eski randevu aynı kalır. C# fiyatı `decimal`, SQLite karşılığı `INTEGER` kuruştur; örneğin 1250,75 TL, 125075 olarak saklanır.

Uygun saat hesabı önce aktif klinik, aktif hizmet, aktif hekim, hizmet ataması ve klinik-hasta bağlantısını doğrular. Seçilen günün klinik saatleriyle hekimin çalışma aralıkları birlikte kullanılır. Her tam dakika olası başlangıç olarak değerlendirilir. Hizmetin tamamı hem klinik saatlerine hem de hekimin tek bir çalışma aralığına sığmalıdır; öğle arasını atlayıp iki aralığı birleştirmek yoktur. Örneğin 09:00–12:00 aralığında 60 dakikalık hizmet 11:00'de başlayabilir; 11:30'da başlayamaz.

Çakışma için `[başlangıç, bitiş)` aralığı kullanılır: `yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis`. Önceki randevunun bittiği dakikada başlayan yeni randevu, diğer kurallar uygunsa kabul edilir. `OnayBekliyor`, `Onaylandi` ve `Tamamlandi` doluluk olarak hesaba katılır. `Reddedildi` ile `IptalEdildi` saati serbest bırakır; geçmiş satırı silinmez.

| Başlangıç durumu | İşlem / sonuç | Yetki ve zaman koşulu |
| --- | --- | --- |
| Yeni talep | `OnayBekliyor` | Yetkili hayvan, hizmet ve hekim; gelecekte uygun saat |
| `OnayBekliyor` | `Onaylandi` | Admin veya atanmış aktif Veteriner; başlangıçtan önce tüm uygunluk kuralları tekrar doğrulanır |
| `OnayBekliyor` | `Reddedildi` | Admin veya atanmış aktif Veteriner |
| `OnayBekliyor` / `Onaylandi` | `IptalEdildi` | Admin, atanmış aktif Veteriner veya hayvanın Üye sahibi; başlangıçtan önce |
| `Onaylandi` | `Tamamlandi` | Admin veya atanmış aktif Veteriner; bitiş saati gelmiş olmalı |
| `Reddedildi` / `IptalEdildi` / `Tamamlandi` | Yeni duruma geçiş yok | Son durumlar yeniden beklemeye alınamaz |

Üye onay, red veya tamamlama yapamaz. Onay sırasında mevcut randevu kendi kendisiyle çakışma sayılmaz ve kayıtlı hizmet süresi kullanılır; güncel hizmet fiyatı eski fiyata yazılmaz. Onay/red yapan kullanıcı ve UTC zamanı saklanır. Daha sonraki iptal/tamamlamada bu alanlar korunur; son işlem için ayrı kullanıcı, zaman ve isteğe bağlı not alanları güncellenir.

Boş saat listesini görmek rezervasyon oluşturmaz. Kaydetme veya durum değiştirme işleminde SQLite yazma transaction'ı kimlik ve uygunluk sorgularından önce açılır. Böylece aynı veritabanına yazan istekler sırayla kontrol edilir; uygunluk denetimi ve kayıt aynı işlemde yapılır. Durum alanı ayrıca EF Core concurrency token olarak kullanılır; izlenen eski bir entity varsa durum işlemi içinde yeniden yüklenir. Kilit, ilişki ve eşzamanlı değişiklik hataları teknik ayrıntılar yerine Türkçe işlem sonucu döndürür.

### Veterinerler, uzmanlıklar ve hizmet atamaları

Her hekim mevcut kliniğe bağlıdır. Ad, soyad ve telefon zorunludur; e-posta ve açıklama isteğe bağlıdır. Hekimin kliniği düzenleme formundan değiştirilemez. Hekim kaydı bir kullanıcı hesabı oluşturmaz; Admin mevcut giriş hesabını hekim profiline ayrıca bağlayabilir.

Uzmanlıklar ortak tanımlardır. `VeterinerUzmanliklari` ara tablosuyla bir hekime birçok uzmanlık, bir uzmanlığa birçok hekim bağlanabilir. `(VeterinerId, UzmanlikId)` birleşik anahtarı aynı atamanın tekrarını engeller. Uzmanlık adının kırpılmış, Unicode biçimi düzenlenmiş ve Türkçe kurallarıyla büyük harfe çevrilmiş karşılığı `NormalizeAd` alanında saklanır; benzersiz indeks aynı adın farklı harf büyüklüğüyle tekrar eklenmesini engeller.

`VeterinerHizmetleri` de aynı biçimde hekim ve hizmet arasında çoktan-çoğa ilişki kurar. Aynı hizmet aynı hekime iki kez atanamaz. Bağlantıdaki `KlinikId`, hem hekimin hem hizmetin kliniğiyle bileşik Foreign Key üzerinden eşleşmek zorundadır; farklı kliniğin hizmeti atanamaz. Checkbox seçimini kaldırıp kaydetmek yalnız atamayı kaldırır, hizmet veya uzmanlık tanımını silmez.

Pasif hekim veya hizmete planlama amacıyla atama yapılabilir; mevcut atamalar da pasife alındığında korunur. `HizmetiSunanVeterinerleriGetirAsync`, belirtilen hizmeti sunan hekimlerden yalnız hekimi ve hizmeti aktif olanları döndürür. Bu sorgu tek başına bir saatte randevu alınabileceğini göstermez.

Uzmanlık/hizmet ataması, müsaitlik, muayene veya randevu kaydı bulunan hekim doğrudan silinemez. Bekleyen/onaylı randevusu yoksa hekim bilgileri düzenlenerek pasife alınabilir. Atanmış uzmanlık ve hizmetler de silinemez; önce gerekli atamalar ve randevu ilişkileri değerlendirilmelidir. İlişkilerde `Restrict` bulunduğu için bağlı kayıtlar kendiliğinden silinmez.

Hekim listesi ad, soyad veya atanmış uzmanlık adına göre LINQ ile filtrelenir. Bu arama SQLite'ın `Contains` davranışını kullanır ve büyük/küçük harfe duyarlıdır. Örneğin `Ayşe` ve `ayşe` aynı sonucu vermeyebilir. Uzmanlık adının tekrarını denetleyen Türkçe normalleştirme, liste aramasına uygulanmaz.

### Haftalık hekim planı

`VeterinerMusaitlikleri`, bir hekimin haftanın belirli günündeki başlangıç ve bitiş saatini tutar. Gün `DayOfWeek`, saatler C# tarafında `TimeOnly`, SQLite'ta `TEXT` olarak saklanır. Aynı gün 09:00–12:00 ve 13:00–17:00 gibi birden fazla aralık eklenebilir; bunlar yalnız modelin nasıl kullanıldığını gösteren örneklerdir.

Saatler dakika hassasiyetinde olmalıdır. Bitiş başlangıçtan sonra gelmelidir; gece yarısını aşan aralıklar desteklenmez. Kapalı günde aralık tanımlanamaz; başlangıç ve bitiş kliniğin o günkü açık saatleri içinde kalmalıdır. Aynı hekimin aynı gündeki aralıkları çakışamaz. Başka hekimlerin planları birbirinden bağımsızdır.

Çakışma kuralı `mevcutBaşlangıç < yeniBitiş && yeniBaşlangıç < mevcutBitiş` şeklindedir. Aralıklar başlangıcı kapsayıp bitişi dışarıda bıraktığı için 09:00–12:00 ve 12:00–13:00 yan yana tanımlanabilir. Hatalı gün, saat sırası ve dakika biçimi sunucuda doğrulanır; geçerli gün, saat ve aynı aralığın tekrarı için veritabanı kısıtları da bulunur.

Klinik saatleri değiştirilirken tüm hekim planları kontrol edilir. Yeni saatler mevcut bir aralığı dışarıda bırakırsa veya o gün kapatılmak istenirse işlem açıklayıcı hatayla reddedilir; önce hekim planı düzenlenmelidir. Saat kontrolü ve kaydı aynı transaction içinde yapılır.

`GunlukPlanGetirAsync`, seçilen tarihin haftalık gününe ait plan aralıklarını; hekimin aktifliği, kliniğin açık olup olmadığı ve istenirse hizmetin aktifliği/atanmışlığıyla birlikte getirir. Bu eski metot planı gösterir. Gerçek randevu doluluğunu ve hizmet süresine göre uygun başlangıçları `IRandevuService.UygunSaatlerAsync` hesaplar. Bekleyen veya onaylı randevuyu çalışma aralığı dışında bırakacak müsaitlik düzenleme/silme işlemi reddedilir.

## CRUD istek akışı

Önce Identity cookie'si doğrulanır, ardından Controller'ın rol veya policy koşulu değerlendirilir. Controller form verisini entity yerine input ViewModel olarak alır ve `ModelState` sonucunu kontrol eder. Yetkili servis rolü ve kaydın kime bağlı olduğunu denetler; iş servisi girdileri doğrulayıp izin verilen alanları entity'ye aktarır. `ApplicationDbContext.SaveChangesAsync` değişikliği SQLite'a yazar. Başarılı POST, detay veya liste sayfasına yönlendirilir; doğrulama hatasında form ve Türkçe hata mesajları tekrar gösterilir. Bulunamayan veya kullanıcının erişemediği kayıtlar HTTP 404 döndürür.

Liste sorguları LINQ ile hazırlanıp EF Core tarafından SQL'e çevrilir. Okuma sorgularında `AsNoTracking`, ilişkili kayıtları getirmek için `Include` kullanılır. Veritabanı çağrıları `async/await` ile beklenir. Formlarda istemci doğrulaması için proje içindeki jQuery Validation dosyaları da kullanılır; sunucu doğrulaması her durumda uygulanır.

### Identity, roller ve kayıt sahipliği

Hayvan sahibi, klinikte takip edilen kişiyi; `ApplicationUser` ise giriş hesabını temsil eder. Bir hesabın en fazla bir sahip profili ve en fazla bir hekim profili olabilir. Her iki profilin `ApplicationUserId` alanı boş kalabilir; böylece hesabı olmayan eski kayıtlar çalışmaya devam eder. Benzersiz indeks yalnız null olmayan bağlantılara uygulanır. Bağlı profili bulunan hesap `Restrict` nedeniyle doğrudan silinemez; klinik kayıtları kendiliğinden silinmez. Hesap silme ekranı henüz yoktur.

Yeni kayıt işlemi kullanıcıyı, sabit Üye rolünü ve yeni sahip profilini tek transaction içinde kaydeder. Başarısızlıkta işlem geri alınır; giriş cookie'si ancak kalıcı kayıt tamamlandıktan sonra oluşturulur. E-posta eşleşmesi eski sahip veya hekim kaydını otomatik sahiplenmek için kullanılmaz. Eski bir klinik kaydını mevcut hesaba yalnız Admin bağlayabilir.

| Rol | İzin verilen işlemler |
| --- | --- |
| Admin | Tüm sahip/hayvan, klinik/hizmet, hekim/uzmanlık, atama ve müsaitlik işlemleri; kullanıcı rolleri/profil bağları, klinik-hasta bağları ve aşı/muayene yönetimi; tüm randevuları yönetme |
| Veteriner | Kendi hekim profili/planı; kendi kliniği/hizmetlerini ve sağlık geçmişini okuma; kendi oluşturduğu sağlık kaydını izin sınırında ekleme/düzenleme; yalnız kendi aktif hekim kimliğine atanmış randevuları oluşturma, görme ve izinli durum işlemleri; sağlık kaydı silemez |
| Üye | Kendi sahip profili/hayvan CRUD ve sağlık geçmişini okuma; kendi hayvanı için açık klinik dosyası üzerinden randevu oluşturma, görme ve zaman koşuluyla iptal; klinik notları ve klinik-hasta bağlarını değiştiremez |

Veteriner, kendi kaydının aktiflik durumunu, kliniğini, hesap bağını veya uzmanlık/hizmet atamalarını değiştiremez. Genel sahip/hayvan CRUD yetkisi Veteriner rolüne açılmaz. Sağlık dosyasında yalnız açık Admin klinik-hasta bağı ve hesabına bağlı aktif hekim kliniği üzerinden erişir. Aynı klinikteki başka kullanıcının oluşturduğu sağlık kaydını okuyabilir; düzenleme yalnız kendi oluşturduğu kayıtta ve muayene için kendi hekim kimliğinde mümkündür. Üye başka bir sahip numarasını forma göndererek hayvan oluşturamaz veya hayvanını başka bir hesaba aktaramaz. Admin bağlantı değişiklikleri ile sahiplik denetimli yazımlar transaction içinde yapılır.

Randevu erişimi sağlık geçmişinden daha dardır: Veteriner aynı kliniğin bütün randevularını göremez; yalnız kendi aktif hekim kimliğine atanmış olanları kullanır. Üye de yalnız kendi hayvanının randevusunu görür. URL veya formdaki randevu/hayvan/hizmet/hekim kimlikleri değiştirilse de servis sorgusu sahiplik, atama ve klinik-hasta bağını denetler. Klinik kimliği hizmetten, işlem yapan kullanıcı gerçek Identity oturumundan belirlenir. Bitiş, ücret, süre ve durum forma eklenerek değiştirilemez. Tüm durum değişiklikleri ve muayene notu yazımı antiforgery korumalı POST işlemleridir.

`IIstekKullanicisi` ve `IstekKullanicisi`, kimliği doğrulanmış gerçek HTTP kullanıcısının kimliğini ve rollerini sağlar. Bu bilgi formdan alınmaz. Dependency Injection, mevcut arayüzlere `YetkiliKlinikKayitService`, `YetkiliKlinikYonetimService` ve `YetkiliVeterinerYonetimService` sarmalayıcılarını verir. Bunlar her çağrıda izin kontrolü yapar; mevcut iş servisleri doğrulama ve ilişki kurallarını korur. Kimlik veya izin yoksa servis listeyi boş, tek kaydı null, yazma sonucunu bulunamadı olarak döndürür. Böylece ileride bu arayüzleri çağıracak farklı giriş noktaları da aynı yetki sınırından geçer.

Genel parola kuralı en az 10 karakter, en az dört farklı karakter, büyük harf, küçük harf, rakam ve semboldür; kayıt formunda üst sınır 128 karakterdir. Parola Identity tarafından hash olarak saklanır. Beş başarısız giriş 15 dakika kilitlenmeye neden olur. Bilinmeyen hesap, yanlış parola ve kilitlenme için aynı genel giriş hatası gösterilir. E-posta gönderimi/doğrulaması henüz uygulanmadığı için hesaplar doğrulanmış e-posta olarak sunulmaz.

Giriş cookie'si HttpOnly ve SameSite=Lax kullanır; Production'da Secure zorunludur. Oturum süresi 30 dakikadır ve etkin kullanımda yenilenir. Rol veya profil bağı değiştiğinde güvenlik damgası yenilenir; her istekteki doğrulama eski cookie'yi reddeder. Çıkış yalnız antiforgery korumalı POST isteğidir. Giriş sonrasında dönüş adresi yalnız uygulama içindeki yerel bir adres olabilir.

## Ekran görüntüleri

Ana sayfa, örnek hasta sayfası ve kayıt yönetimi ekranları bulunuyor. Veteriner, uzmanlık, atama ve haftalık plan ekranlarının yanında kayıt/giriş/profil, erişim engellendi, Admin kullanıcı yönetimi, klinik hasta dosyası, aşı/muayene geçmişi ve randevu ekranları mevcut. Henüz ekran görüntüsü eklenmedi. Masaüstü/mobil görsel ve klavye etkileşim kontrolleri tamamlandığında gerçek görüntüler bu bölüme eklenecek.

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
| POST | `/api/v1/randevular` | Yeni randevu; 201 ve Location |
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

MCP, bir istemcinin sunucudaki araçları isim, açıklama ve girdi şemasıyla keşfedip çağırmasını sağlayan protokoldür. REST API, kaynakları HTTP rotalarıyla sunar; MCP, istemciye keşfedilebilir araçlar sunar. Ücretli bir model aboneliği gerekmez. İki giriş de aynı uygulama servislerini ve kullanıcı erişim kurallarını kullanır.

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
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId`, `randevuTarihi` (`yyyy-MM-dd`), `baslangicSaati` (`HH:mm`), isteğe bağlı `aciklama` (2000 karakter) | Gerçek SQLite kaydı ve `RandevuDto`; başlangıç durumu `OnayBekliyor`. **Veri yazar**, otomatik tekrar için uygun değildir |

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

### MCP Inspector ve gerçek istemci doğrulaması

Resmî [MCP Inspector](https://github.com/modelcontextprotocol/inspector) arayüzünde sunucu ekleyin; taşıma **Streamable HTTP**, adres `http://localhost:5080/mcp`, kişisel başlık `Authorization: Bearer <accessToken>` olsun. Sürümün Server Settings/Headers alanından başlığı girip bağlantı ve araç listesini açın. Token süresi dolunca yenisini alın; tokenı ekran görüntülerine veya paylaşılacak yapılandırmaya koymayın. Tarayıcıdan farklı origin ile doğrudan bağlantı, bu sunucunun CORS/Origin kuralları nedeniyle reddedilir. Inspector'ın native/proxy taşıması Origin göndermemeli veya uygulamanın aynı origin'ini kullanmalıdır; bağlantı için sunucu korumalarını kaldırmayın.

Bu geliştirme oturumunda kullanılabilir bağlı tarayıcı bulunmadığı için **Inspector arayüz bağlantısı ve ekran görüntüsü doğrulanmadı**. Gerçek protokol kanıtı, resmî C# SDK'nın `HttpClientTransport` istemcisiyle dört aracın keşfedildiği ve çağrıldığı entegrasyon testleridir; sahte görsel üretilmedi. Son teslimde güvenli gerçek istemci ekran görüntüsü ayrıca alınmalıdır. Son arayüz doğrulaması (17 Aralık 2026): önceki 861 test korunarak **895/895 .NET testi** ve **21/21 JavaScript testi** başarılı; 34 yeni Razor/menü/form/erişilebilirlik HTTP vakası ve 10 yeni menü/hizmet özeti JS vakası bulunuyor. Build 0 hata/0 uyarı, iki doğrudan/transitif NuGet denetimi temiz. Backend/API/MCP ve yedi migration korunuyor. HTTP ve DOM taklidi testleri gerçek tarayıcı değildir; dört ekran genişliğinde görsel, native validation ve ekran okuyucu kontrolleri bekliyor.

Testleri çalıştırmak için:

```sh
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --filter 'FullyQualifiedName~Mcp'
```

## Kontroller

- `tests/Vetsystem.Tests` içindeki önceki sahip/hayvan/klinik/hizmet ve hekim yönetimi senaryoları korunur. Veritabanı testleri bağımsız gerçek SQLite bağlantıları kullanır; mevcut yerel verileri değiştirmez.
- İş kuralı testleri hekim CRUD, uzmanlık/hizmet atamaları, çapraz klinik atamasının reddi, güvenli silme, pasiflik, günlük plan, saat çakışması ve eşzamanlı plan yazımlarını kapsar.
- Identity testleri kayıt, parola kuralları, sabit Üye rolü, eski e-postayla profil sahiplenmenin engellenmesi, giriş/kilitlenme, cookie, çıkış, antiforgery ve dönüş adreslerini denetler.
- Yetki testleri Controller rol/policy koşullarının yanında servislerin sahiplik sınırlarını kontrol eder. Başka kullanıcıya ait kimlik numarası göndererek okuma, güncelleme, silme veya hayvan ekleme girişimleri ayrıca ele alınır.
- Migration testleri Identity ve hesap bağlantısı şemasını, isteğe bağlı benzersiz bağlantıları ve eski kayıtları koruyan yükseltmeyi denetler.
- Sağlık modülü test kapsamı aşı/muayene CRUD, tarih ve sonraki doz kuralları, klinik-hasta/hekim ilişkileri, kayıt kaynağı, sahte form kimliği ve rol/nesne sınırlarını içerir. Gerçek SQLite ilişkileri ve MVC HTTP akışı kullanılır; güncel sonuçlar son doğrulamada kaydedilir.
- Son doğrulama (12 Aralık 2026): uygulama ve test restore başarılı; açık proje yoluyla uygulama build'i 0 hata/0 uyarı. Toplam 516/516 otomatik vaka geçti, başarısız veya atlanan yok. Önceki 371 vaka korundu; 145 yeni randevu vakasının 59'u servis, 22'si SQLite kısıtları, 3'ü ayrı disk bağlantılarıyla eşzamanlılık, 1'i veri koruyan migration ve 60'ı gerçek Identity/cookie/antiforgery MVC HTTP kontrolüdür. HTTP kapsamı Development/Production rol matrisi, URL/form ID değişiklikleri ve tamamlanan randevudan muayene notu oluşturmayı içerir. Önceki Production demo cookie engeli de başarılıdır.
- Son API doğrulaması (15 Aralık 2026): iki restore başarılı, build 0 hata/0 uyarı; önceki 516 vaka ve 158 yeni vaka birlikte **674/674** geçti, 0 başarısız/0 atlanan. Yeni kapsam 147 gerçek Identity/cookie/antiforgery API HTTP vakası ve 11 sorgu/SQL servis vakasıdır. 200/201/400/401/403/404/409; DTO ve gizli alanlar, IDOR, kapsamdan sonra sayım, sıralama/sayfalama, tüm durum POST'larında CSRF, paralel rezervasyon, snapshot, exact para toplamı, N+1, Production/Development OpenAPI ve güvenli 500 yanıtı doğrulandı. İki projenin doğrudan/transitif NuGet denetimi temiz. SDK 10.0.405 ve runtime 10.0.16 kurulu; model farkı yok, yeni migration oluşturulmadı.
- Son MCP 11A doğrulaması (16 Aralık 2026): iki restore ve build başarılı, 0 hata/0 uyarı. Önceki 674 test korunarak **769/769** vaka geçti; 0 başarısız/0 atlanan. Yeni 95 vaka: 33 resmî SDK protokol/araç, 24 Identity/erişim güvenliği ve 38 Host/Origin/IP/Production sınırı. Gerçek SDK keşfi ve iki araç çağrısı, REST DTO eşitliği, rol/IDOR, cookie+CSRF ile erişim üretimi, yalnız Bearer kabulü, süre sonu/stamp/rol/kilit/silinmiş kullanıcı, Admin cookie'sinin Üye erişimini genişletememesi ve Production HTTP/HTTPS kapısı doğrulandı. Testler `WebApplicationFactory` üzerinden resmî SDK'nın HTTP taşımasını kullanır; Inspector arayüzü veya public dağıtım testi değildir. İki NuGet denetimi temiz; SQLite integrity `ok`, FK ihlali 0, altı migration ve yedi trigger korunmuş, model değişikliği yok.
- Son MCP 11B doğrulaması (16 Aralık 2026): **800/800** test başarılı, 0 başarısız/0 atlanan. Önceki 769 vaka korunup dört araç sözleşmesine uyarlandı; 31 yeni gerçek SDK/izole SQLite vakası eklendi. Toplam MCP kapsamı 126 vakadır. Üye/Veteriner/Admin ile dört aracın keşfi ve çağrısı; ID/ad ile aşı okuma, aynı isim ayrıştırma, diğer sahip/klinik kayıtlarının gizlenmesi, görünür sayfadan bağımsız en yakın kayıtlı doz, gerçek randevu yazma, OnayBekliyor ve kullanıcı/fiyat/süre/bitiş snapshot, sahte argümanlar, güvenli hata, aynı isteğin tekrarı ve iki SDK istemcisinin aynı slota yarışı doğrulandı. İki restore ve build başarılı, son derlemede hata/uyarı yok; doğrudan/transitif iki NuGet denetimi temiz. Asıl SQLite ve mevcut altı migration/yedi trigger değişmedi; integrity ok/FK ihlali 0, model farkı yok. Inspector arayüzü ve çağrı ekran görüntüsü bağlı tarayıcı bulunmadığından doğrulanmadı; bu teslim işi bekliyor.
- Önceki sağlık sürümünde `20261209100311_AddHealthRecordsAndClinicPatients` uygulanmış ve beş migration doğrulanmıştı. Eski 17 tablonun içerikleri ve hesap bağları korunmuş; yeni üç sağlık tablosu boştu. Dolu 17 eski tabloyla yükseltme testi bütün eski kolonları, ID'leri, parola hash'lerini ve ilişkileri korudu. Randevu migration'ının güncel veri koruma ve bütünlük sonucu ayrıca doğrulanır.
- `20261211204120_AddAppointmentSchedulingAndExamLinks` yedek sonrası yerel veritabanına uygulandı. Altı migration ve yedi trigger mevcut; bekleyen model farkı yok. Eski 20 tablonun bütün eski kolon/satır/ilişkileri korundu; randevu tablosu boş, deneme kaydı eklenmedi. SQLite integrity kontrolü `ok`, Foreign Key hatası yok. Ayrıca 20 tablonun da dolu olduğu bağımsız yükseltme testi geçti. Muayene tablosu, veriler açık kolon eşlemesiyle kopyalanarak aynı transaction içinde yenilenir; trigger'lar yenilemeden sonra kurulur ve FK kontrolleri kapatılmaz.
- Otomatik HTTP testleri gerçek tarayıcıda görsel, native validation, klavye veya ekran okuyucu kontrolünün yerine geçmez. Public sunucuya dağıtım yapılmadı.

- Son CRUD/validation/frontend API doğrulaması (16 Aralık 2026): önceki 800 vaka adı korunarak **861/861** .NET testi geçti; 61 yeni vaka (29 servis/SQLite/migration/yarış, 26 MVC/API HTTP, 6 demo giriş sınırı), 0 başarısız/0 atlanan. Gerçek JavaScript dosyası ayrıca Node DOM taklidiyle **11/11** davranış testini geçti; bu sayı .NET toplamına dahil değildir ve gerçek tarayıcı testi değildir. İki restore/build ve iki doğrudan/transitif NuGet denetimi başarılı. Yedekli trigger migration'ı uygulandı; eski tablo içerikleri aynı, SQLite integrity ok/FK ihlali 0, 23 tablo/7 migration/7 trigger ve bekleyen model farkı yok. Bağlı tarayıcı olmadığı için görsel/mobil/ekran okuyucu doğrulaması bekliyor.

Testleri çalıştırmak için:

```sh
dotnet restore tests/Vetsystem.Tests/Vetsystem.Tests.csproj
dotnet test tests/Vetsystem.Tests/Vetsystem.Tests.csproj --no-restore
node --test tests/Vetsystem.Tests/Frontend/*.test.cjs
```

## Sonraki adım

Son teslim: mevcut CRUD akışlarının gerçek tarayıcı/mobil/uçtan uca kontrolleri, temiz kurulum, gerçek ekran görüntüleri ve teslim belgeleri. MCP istemcisinden çağrı ekran görüntüsü ayrıca tamamlanmalıdır.
