# Vetsystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci bilgileri

- **Öğrenci numarası:**
- **Ad-soyad:**
- **Ders grubu:**

## Proje açıklaması

Vetsystem, bir veteriner kliniğinde hayvan sahiplerini, hayvan hastaları, randevuları ve muayene geçmişini takip etmek için geliştirmeyi planladığım bir web uygulamasıdır. Amacım, klinik çalışanlarının hasta bilgilerine ve günlük randevulara aynı uygulamadan ulaşabilmesini sağlamaktır.

## Geliştirme durumu

Proje henüz başlangıç aşamasında. Git deposu ve GitHub bağlantısı hazır; .NET SDK seçimi `global.json` dosyasında tanımlı. Henüz MVC projesi, veritabanı veya çalışan bir ekran oluşturulmadı. Uygulama ve test projesi bulunmadığından build ve test sonucu da yok.

Planladığım özellikler:

- Hayvan sahibi ve hayvan hasta kayıtlarını oluşturma ve güncelleme.
- Hastaların muayene geçmişini görüntüleme.
- Randevu oluşturma, listeleme, güncelleme ve iptal etme.
- Günlük randevuları görüntüleme ve randevu çakışmalarını kontrol etme.
- Kullanıcı girişi ve rollere göre işlem yetkileri.

## Teknolojiler

Şu anda proje ortamında .NET SDK 10.0.404 kullanılıyor. SDK seçimi `global.json` ile ayarlandı. Sürüm takibi için Git, uzak depo için GitHub kullanılıyor.

Uygulamayı .NET 10 üzerinde ASP.NET Core MVC ve C# ile geliştirmeyi planlıyorum. Verilerin saklanması için SQLite ve Entity Framework Core, kullanıcı hesapları ve roller için ASP.NET Core Identity kullanılacak. Bu bileşenler henüz uygulamaya eklenmedi. REST API ve MCP (Model Context Protocol) bölümleri de henüz geliştirilmedi.

## Kurulum ve çalıştırma

Geliştirme ortamında Git ve .NET 10 SDK kurulu olmalı. `global.json`, 10.0.404 sürümünü veya aynı 10.0.4xx özellik bandındaki uygun daha yeni bir yama sürümünü seçer.

Depoyu ilk kez indirmek için:

```sh
git clone https://github.com/furkanuzunz/Vetsystem.git
cd Vetsystem
dotnet --version
```

Son komut, proje klasöründe seçilen SDK sürümünü gösterir. Mevcut ortamda çıktısı `10.0.404` olarak doğrulandı.

Henüz `.csproj` dosyası olmadığı için bu sürümde uygulamayı başlatacak bir `dotnet run` komutu yok. MVC projesi oluşturulduğunda paket yükleme, derleme ve çalıştırma komutları gerçek proje yoluyla bu bölüme eklenecek.

## Veritabanı modeli

Henüz model sınıfları, DbContext veya Migration oluşturulmadı. Veritabanı modeli hazır olduğunda tablolar, alanlar, birincil ve yabancı anahtarlar ile tablolar arasındaki ilişkiler burada açıklanacak. İlişki şeması da oluşturulan modele göre eklenecek.

## Ekran görüntüleri

Henüz çalışan bir ekran yok. Randevu ve hasta kayıt ekranları tamamlandıkça uygulamadan alınan gerçek ekran görüntüleri, kısa açıklamalarıyla bu bölüme eklenecek.

## REST API

Henüz REST API uç noktası geliştirilmedi. API hazır olduğunda her uç noktanın HTTP metodu, adresi, yetki gereksinimi, istek ve yanıt örnekleri ile durum kodları burada yer alacak.

## MCP

Henüz MCP sunucusu oluşturulmadı. Bu bölüm, sunucu geliştirildiğinde sunduğu araçların adları, görevleri, girdileri, çıktıları ve bağlantı adımlarıyla doldurulacak.

## Sonraki adım

.NET 10 MVC proje iskeletini oluşturmak ve ilk Controller-View akışını çalıştırmak. Yeni özellikler tamamlandıkça geliştirme durumu, kurulum komutları ve ilgili rapor bölümleri güncellenecek.
