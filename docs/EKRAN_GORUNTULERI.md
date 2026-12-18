# Gerçek uygulama ve MCP ekran görüntüleri

18 Aralık 2026’da kullanıcı tarafından sağlanan **23 beklenen PNG** dosyasının tamamı açılarak içerik ve dosya adı açısından incelendi. Aşağıdaki **21 dosya** yayın kapsamına uygundur; **12 tanesi README’de** ilgili açıklamaların altında gösterilir. Orijinal görüntüler değiştirilmedi. Chrome ekranları mevcut izole `http://localhost:5086` ortamından, Terminal görüntüsü resmî MCP Inspector CLI’den alınmıştır. Bunlar tam tarayıcı etkileşim veya mobil kabul testi değildir.

Örnek klinik, hekim, sahip ve hasta bilgileri kurgusaldır. Dosya içeriğinde açık parola, Bearer, cookie veya API anahtarı görünmez. Dolmuş parola alanı bulunan giriş görüntüsü ve kurgusal olduğu doğrulanmamış kişisel e-posta içeren kullanıcı yönetimi görüntüsü yayın kapsamı dışındadır; bu dosyalara paylaşılabilir bağlantı verilmez. Yerel kullanıcı notu ve başarısız Gemini denemesi arşivi de yayın kapsamı dışındadır.

## İncelenen ve yayın kapsamına uygun görüntüler

| Dosya | Rol ve adres | Görünen gerçek içerik | README |
| --- | --- | --- | --- |
| [02-admin-hesabim.png](screenshots/02-admin-hesabim.png) | Admin; `/Hesap/Profil` | Başarılı oturum ve Admin rolü; gerçek parola gösterilmez. | Ek görüntü |
| [03-admin-ana-sayfa.png](screenshots/03-admin-ana-sayfa.png) | Admin; `/` | Ana sayfa ve Quiet Motion tasarımı. | Gösteriliyor |
| [04-admin-yonetim-menusu.png](screenshots/04-admin-yonetim-menusu.png) | Admin; `/` | Yönetim menüsü ve yönetim ekranlarına bağlantılar. | Ek görüntü |
| [05-admin-klinik-bilgileri.png](screenshots/05-admin-klinik-bilgileri.png) | Admin; `/KlinikYonetimi` | Tek klinik iletişim bilgileri ve haftalık çalışma saatleri. | Gösteriliyor |
| [06-admin-hizmetler.png](screenshots/06-admin-hizmetler.png) | Admin; `/Hizmetler` | Yedi hizmet; süre/ücret, aktiflik ve CRUD bağlantıları. | Gösteriliyor |
| [07-admin-veterinerler.png](screenshots/07-admin-veterinerler.png) | Admin; `/Veterinerler` | Üç kurgusal hekim, atanmış uzmanlıklar ve haftalık plan bağlantısı. | Gösteriliyor |
| [08-admin-uzmanliklar.png](screenshots/08-admin-uzmanliklar.png) | Admin; `/Uzmanliklar` | Beş uzmanlık ve yönetim işlemleri. | Gösteriliyor |
| [10-admin-randevu-listesi.png](screenshots/10-admin-randevu-listesi.png) | Admin; `/Randevular` | 11 randevu; filtreler, durumlar ve zamanı geçmiş talep işareti. | Ek görüntü |
| [11-admin-gecmis-randevu.png](screenshots/11-admin-gecmis-randevu.png) | Admin; `/Randevular/Details/6` | Geçmiş bekleyen talep için neden onaylanamadığını açıklayan uyarı. | Ek görüntü |
| [12-admin-gelecek-randevu.png](screenshots/12-admin-gelecek-randevu.png) | Admin; `/Randevular/Details/11` | Gelecek bekleyen talep; kayıtlı süre/ücret, Türkiye zamanı ve işlem düğmeleri. | Ek görüntü |
| [13-uye-sahip-profilim.png](screenshots/13-uye-sahip-profilim.png) | Üye; `/HayvanSahipleri` | Deniz Örnek kişisel profili; Misket, Tarçın, Limon. | Gösteriliyor |
| [14-uye-hayvanlarim.png](screenshots/14-uye-hayvanlarim.png) | Üye; `/EvcilHayvanlar` | Deniz Örnek’in üç hayvanı, tür/ırk ve CRUD bağlantıları. | Ek görüntü |
| [15-uye-misket-detay-ve-asi.png](screenshots/15-uye-misket-detay-ve-asi.png) | Üye; `/EvcilHayvanlar/Details/1` | Misket tür/ırk/doğum/kilo ve iki aşı/sonraki doz tarihleri. | Gösteriliyor |
| [16-uye-misket-asi-ve-muayene.png](screenshots/16-uye-misket-asi-ve-muayene.png) | Üye; `/EvcilHayvanlar/Details/1` | Misket aşıları ve geçmişten girilmiş muayenesi; tamamlanmış randevu iddiası yok. | Gösteriliyor |
| [17-uye-randevularim.png](screenshots/17-uye-randevularim.png) | Üye; `/Randevular` | Üyenin kapsamındaki dokuz randevu, filtreler ve geçmiş bekleyen uyarısı. | Ek görüntü |
| [18-uye-yeni-randevu.png](screenshots/18-uye-yeni-randevu.png) | Üye; `/Randevular/Create` | Henüz doldurulmamış talep formu; yüklenmiş uygun saat sonucu göstermez. | Gösteriliyor |
| [19-veteriner-randevu-listesi.png](screenshots/19-veteriner-randevu-listesi.png) | Veteriner; `/Randevular` | Atanmış randevular; yeni randevu düğmesi yok. | Ek görüntü |
| [20-veteriner-randevu-onay.png](screenshots/20-veteriner-randevu-onay.png) | Veteriner; `/Randevular/Details/11` | Kendi gelecekteki talebinde onay/red bağlantıları; tamamlanmış işlem sonucu değildir. | Gösteriliyor |
| [21-veteriner-muayene-gecmisi.png](screenshots/21-veteriner-muayene-gecmisi.png) | Veteriner; `/MuayeneKayitlari` | Yetkili klinik sağlık geçmişi; Tarçın’ın tamamlanan randevuya bağlı muayenesi. | Ek görüntü |
| [22-veteriner-muayene-detayi.png](screenshots/22-veteriner-muayene-detayi.png) | Veteriner; `/MuayeneKayitlari/Details/4` | Tarçın tamamlanan randevuya bağlı muayene notu, gözlem ve tanı alanları. | Gösteriliyor |
| [23-mcp-inspector-canli-cagrilar.png](screenshots/23-mcp-inspector-canli-cagrilar.png) | Inspector CLI; `/mcp` | Resmî Inspector CLI 2.19.0; dört araç keşfi, üç canlı okuma; yazma çağrısı bu görüntüde yok. | Gösteriliyor |

## MCP kanıtının sınırı

`23-mcp-inspector-canli-cagrilar.png`, resmî **Inspector CLI 2.19.0** bağlantısı, Streamable HTTP adresi, dört araç adı ve üç gerçek `tools/call` sonucunu gösterir. Kısa Terminal sunumu canlı istemci yanıtlarından gelir; Web UI, JSON oynatımı veya Gemini AI cevabı değildir. `randevu_olustur` bu görüntüde çağrılmamıştır. Önceki yazma çağrısının argüman, sonuç ve SQLite teyidi [MCP JSON kanıtında](kanitlar/mcp-gercek-cagrilar.json) korunur; yeni kayıt üretilmemiştir.

İstemcinin `suppressNotificationStream: true` ayarı [token içermeyen yapılandırmada](kanitlar/inspector-stateless.config.json) bulunur. Sunucunun Host/Origin/IP, Development, Bearer ve kullanıcı sahipliği denetimleri değişmemiştir.

## Görsel kabulde kalanlar

- Yeni randevu görüntüsü boş formdur; seçilmiş hayvan/hizmet/hekimle yüklenmiş uygun saatlerin form üzerinde gösterildiği ek görüntü henüz yoktur. Inspector görüntüsünde gerçek uygun saat yanıtı vardır.
- 375/400/768/1280/1440 px etkileşim, tablo kayması, menü ve form taşması için tamamlanmış bir kabul kaydı yoktur.
- Klavye sırası ve görünür odak, native validation, ağ hatası/yükleniyor/boş durum, JavaScript kapalı fallback, ekran okuyucu, %200 zoom ve reduced motion kabulü ayrı yapılmalıdır.
- Gemini modelinin başarılı doğal dil yanıtı doğrulanmamıştır. Gerçek MCP çağrıları bu eksiklikten ayrı gösterilmiştir.
- Görseller ve güncel rapor henüz yayımlanmadığından GitHub’daki görsel bağlantıları/render kabulü bekler.
