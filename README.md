# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirdiğim bir web uygulamasıdır. İlk aşamada .NET 10 MVC iskeletini, Türkçe bir karşılama sayfasını ve örnek hasta listesini hazırladım.

## Geliştirme durumu

Tamamlananlar:

- Kök dizinde ASP.NET Core MVC uygulaması oluşturuldu.
- Bootstrap 5 ile Türkçe ve farklı ekran boyutlarına uyarlanan ana sayfa hazırlandı.
- Hizmetler, veterinerler ve randevular için planlanan modüller tanıtıldı.
- Controller'dan ViewModel aracılığıyla Razor View'a veri aktarımı uygulandı.
- `/Klinik/Ornek` sayfasında Mavi, Zeytin ve Pati adlı üç örnek hasta gösteriliyor.

Örnek kayıtlar her istekte yeniden hazırlanır. Gerçek hasta bilgisi kullanılmaz; veri ekleme, düzenleme, silme veya kalıcı kayıt işlemi henüz yok.

Planlananlar:

- Hayvan sahibi, hasta ve muayene kayıtlarının yönetimi.
- Randevu oluşturma, güncelleme, iptal etme ve çakışma kontrolü.
- Veteriner bilgileri ve çalışma takvimi.
- Kullanıcı girişi ve rollere göre yetkilendirme.
- Veritabanı bağlantısı, REST API ve MCP sunucusu.

## Teknolojiler

Şu anda .NET 10, ASP.NET Core MVC, C#, Razor ve Bootstrap 5.3.3 kullanılıyor. Bootstrap dosyaları proje içinde bulunuyor; sayfalar için CDN bağlantısı gerekmiyor. Sürüm takibi Git ile yapılıyor. `global.json`, SDK 10.0.404 sürümünü veya aynı özellik bandındaki uygun daha yeni bir yamayı seçiyor.

SQLite, Entity Framework Core ve ASP.NET Core Identity sonraki aşamalar için planlandı; henüz projeye eklenmedi.

## Kurulum ve çalıştırma

.NET 10 SDK gereklidir. `Vetsystem.csproj` dosyasının bulunduğu kök klasörde:

```sh
dotnet restore Vetsystem.csproj
dotnet build Vetsystem.csproj --no-restore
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

## MVC örneği

`/Klinik/Ornek` isteği, varsayılan rota üzerinden `KlinikController` içindeki `Ornek` action'ına ulaşır. Action bir `KlinikOrnekViewModel` oluşturur ve `return View(model)` ile `Views/Klinik/Ornek.cshtml` dosyasına gönderir. Razor, listedeki kayıtları HTML tabloya dönüştürür. Bu sayfa bir REST API uç noktası değil, HTML döndüren bir MVC sayfasıdır.

## Veritabanı modeli

Henüz DbContext, Entity Framework Core veya Migration oluşturulmadı. Mevcut ViewModel sınıfları yalnızca ekranda gösterilecek veriyi taşır; veritabanı tabloları değildir. Veritabanı eklendiğinde tablo alanları, anahtarlar ve ilişkiler bu bölümde açıklanacak.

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
- Henüz ayrı bir birim test projesi yok; bu aşamada çalışan uygulamaya HTTP ve HTML kontrolleri uygulandı.

## Sonraki adım

Hasta ve hayvan sahibi bilgilerinin veri modelini tasarlamak, ardından SQLite ve EF Core ile kalıcı kayıt aşamasına geçmek.
