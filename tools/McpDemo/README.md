# Vetsystem — MCP canlı sunum istemcisi

Proje kökünde çalıştırın:

```sh
/bin/zsh tools/McpDemo/run.command
```

Önceden hazırlanmış **http://localhost:5086** Development demosu açık olmalıdır. Komut sunucu başlatmaz, veritabanı hazırlamaz ve 5080'e bağlanmaz. .NET 10 SDK ile resmî `ModelContextProtocol` **2.4.1** paketi kullanılır; mevcut paket önbelleği yeterliyse yeni kurulum gerekmez.

İstemci mevcut Development Admin ayarını proje dışındaki .NET User Secrets'tan okuyarak normal Identity girişini yapar. Antiforgery doğrulamasından sonra kişisel beş dakikalık Bearer alır. Kullanıcı adı/parola/token ekrana veya dosyaya yazılmaz. Sunucu yetkileri ve kayıt sahipliği aynı kalır. Bu, yapay zekâ cevabı veya kayıt oynatımı değildir.

## Gösterilen canlı sorular

1. **Kliniğimizde hangi veterinerler var?** `veterinerleri_listele` sonucu gösterilir.
2. **Misket'in kayıtlı aşıları neler?** `asi_takvimi_getir`, adla sorgulanır; aşı adı, uygulama ve sonraki doz tarihleri yazılır. Aynı adlı birden fazla yetkili kayıt varsa seçilen ID açıklanır. Kayıt yoksa bilgi uydurulmaz.
3. **Seçilen hekim hangi saatlerde müsait?** Canlı hekim yanıtından aktif bir hekim ve aktif hizmeti seçilir. Türkiye saatine göre yarından başlayıp en çok 14 gün sorgulanır; ilk uygun günün gerçek başlangıç saatlerinden en fazla 10'u gösterilir. Boş sonuçlar randevu varmış gibi sunulmaz.

`randevu_olustur` keşfedilir ve açıklanır; **çağrılmaz**. İstemci yalnız üç okuma aracı adına izin verir. Veri sorguları gerçek MCP `tools/list` / `tools/call` üzerinden gider; SQLite dosyaları açılmaz. Yalnız giriş ve Bearer üretimi için mevcut Identity HTTP uçları kullanılır.

## Dosyalar ve derleme

- `run.command`: Tek komutla derleme ve çalıştırma; derleme çıktıları geçici klasörde tutulur ve iş bitince temizlenir.
- `McpDemo.csproj`: Uygulamadan bağımsız küçük .NET 10 konsol projesi.
- `Directory.Build.props`: Yalnız bu istemcinin `bin/obj` dosyalarını proje dışına yönlendirir; MVC projesinin derlemesine karışmaz.
- `Client.cs.source`: Açıkça derlemeye alınan C# kaynağı. Bu uzantı, kökteki MVC projesinin alt klasörlerdeki `.cs` dosyalarını yanlışlıkla derlemesine engel olur; ana proje değiştirilmez.

Bu klasör eski `exports/` yardımcılarına, demo manifestine, Inspector kurulumuna veya veritabanına bağımlı değildir. Yalnız çalışan 5086 uygulaması, .NET SDK, resmî istemci paketi ve mevcut güvenli giriş ayarı gerekir.

Başka bir mevcut hesapla çalışılacaksa kullanıcı adı/parola yalnız süreç ortamındaki `VETSYSTEM_DEMO_USER` ve `VETSYSTEM_DEMO_PASSWORD` üzerinden birlikte sağlanabilir. Gerçek parolayı komut satırına, shell geçmişine, bu belgeye veya dosyaya yazmayın. Böyle bir değişiklik sunucuda yeni yetki vermez; örneğin Misket'e erişemeyen Üye onun sağlık bilgisini göremez.

Derleme sorunu incelemesi (sır içermeyen komut):

```sh
dotnet build tools/McpDemo/McpDemo.csproj --property:McpDemoBuildRoot=/tmp/vetsystem-mcp-demo-check
```

Bağlantı/giriş hatasında 5086'nın Development ortamında açık olduğunu ve mevcut demo ayarını kontrol edin. İstemci parola denemelerini kendiliğinden tekrarlamaz; kullanıcı hesabı veya sunucu yapılandırması değiştirmez. Ctrl+C ile çıkılabilir. Başarılı sunum çıkış kodu 0, bağlantı/kimlik hatası 1, gereken yetkili kayıt eksikse 2'dir.
