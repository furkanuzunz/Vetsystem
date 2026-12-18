# Veritabanı modeli

Vetsystem, EF Core Code First ve SQLite kullanır. C# entity sınıfları ile Fluent API ilişkileri migration kaynaklarına çevrilir. `ApplicationDbContext`, Identity için `IdentityDbContext<ApplicationUser>` sınıfından türemiştir. Bu belge ve diyagramlar model yapılandırmaları, yedi migration ve SQLite şemasındaki gerçek foreign key kısıtları karşılaştırılarak hazırlanmıştır; hasta veya hesap satırları içermez.

Modelde **14 klinik alan tablosu, 7 Identity tablosu ve 2 EF altyapı tablosu** bulunur: toplam **23 tablo**. SQLite’ın `sqlite_sequence` gibi kendi iç tabloları bu sayıya dahil değildir. Uygulamanın tek klinik yönetimi, modelde farklı klinik kimliklerine ait kayıtların ilişki bütünlüğünü korumasından ayrıdır.

## Klinik alanı

Kutularda anahtarlar ve ilişkiyi anlamak için seçilen alanlar yer alır; bütün kolonların dökümü değildir. Tablo adları SQLite ile aynıdır. `PK` birincil anahtar, `FK` başka tabloya bağlanan alan, `UK` tek alanlı benzersiz indekstir. Birden fazla `PK` işareti birleşik anahtarı belirtir. `||` tam bir, `o|` sıfır veya bir, `o{` sıfır veya daha çok kaydı gösterir. Çizgi etiketi bağımlı tablodaki FK alanlarını belirtir.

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

Bir hayvan sahibinin birçok hayvanı olabilir; her hayvanın tek sahibi vardır. Klinik çalışma saatleri, hizmetler ve hekimler bir kliniğe bağlıdır. `VeterinerUzmanliklari` hekim–uzmanlık; `VeterinerHizmetleri` hekim–hizmet çoktan çoğa ilişkilerini iki ayrı ara tabloyla kurar. Bir hekimin birden fazla haftalık müsaitlik aralığı olabilir.

`KlinikHastaKayitlari`, hayvan ile kliniğin `(EvcilHayvanId, KlinikId)` anahtarlı bağıdır. Bir hayvanın başka kliniğe ait dosyasıyla sağlık kayıtları karıştırılamaz. Aşı, muayene ve randevu bu klinik dosyasına birleşik FK ile bağlanır. Aşı kaydında hekim FK’si yoktur; muayenede hekim bağlantısı vardır.

`VeterinerHizmetleri` içindeki iki birleşik FK aynı `KlinikId` değerini paylaşır: `(VeterinerId, KlinikId)` ve `(HizmetId, KlinikId)`. Böylece başka klinikteki hekim ve hizmet birbirine atanamaz. Randevuda da hasta dosyası, hekim ve hizmet aynı klinik alanı üzerinden bağlanır. `KlinikId` taşıyan her tabloda kliniğe ayrıca doğrudan FK bulunduğu varsayılmamalıdır; bütün gerçek FK’ler aşağıda listelenmiştir.

Bir randevu en fazla bir muayeneye bağlanabilir. Geçmiş muayenenin randevusu boş kalabilir; randevudan gelen muayenede bağlantı zorunludur. Bu nedenle diyagramdaki randevu–muayene ilişkisi iki tarafta da isteğe bağlı bire birdir. `(RandevuId, EvcilHayvanId, KlinikId, VeterinerId, MuayeneTarihi)` birleşik FK’si hayvan, klinik, hekim ve tarihi randevuyla eşleştirir; `RandevuId` için ayrıca benzersiz filtreli indeks vardır. Tamamlanma ve sonradan değiştirmeme kuralları SQLite tetikleyicileriyle de korunur.

Hizmetin `Ucret` C# özelliği SQLite’ta `UcretKurus` adlı INTEGER kolonda saklanır. Randevunun `HizmetUcreti` ve `HizmetSuresiDakika` alanları rezervasyon anındaki bilgiyi korur. C# `DateOnly` ve `TimeOnly` değerleri SQLite şemasında TEXT olarak saklandığından diyagramda `string` görünür.

## Identity ve profil bağlantıları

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
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"
    AspNetUsers ||--o{ AspNetUserClaims : "UserId"
    AspNetUsers ||--o{ AspNetUserLogins : "UserId"
    AspNetUsers ||--o{ AspNetUserTokens : "UserId"
    AspNetRoles ||--o{ AspNetRoleClaims : "RoleId"
    AspNetUsers o|--o| HayvanSahipleri : "ApplicationUserId"
    AspNetUsers o|--o| Veterinerler : "ApplicationUserId"
```

`ApplicationUser` tablosunun gerçek adı `AspNetUsers` olur. `AspNetUserRoles` kullanıcı–rol çoktan çoğa bağını kurar; kullanıcı/rol claim, giriş sağlayıcısı ve token tabloları standart Identity şemasındandır. Hekim ve hayvan sahibi profilleri kullanıcı hesabından ayrıdır: nullable ve benzersiz `ApplicationUserId` ile isteğe bağlı bire bir bağlanır. Her iki profil bağlantısı kendi içinde benzersizdir; veritabanında iki profil türünü tek bir ortak profil tablosuna dönüştüren veya aralarında genel dışlama koyan bir kısıt yoktur.

Klinik hasta, aşı, muayene ve randevudaki `OlusturanKullaniciId` kaydı oluşturan hesabı gösterir. Randevuda isteğe bağlı `OnayRedKullaniciId` ve `SonIslemKullaniciId` ayrıca tutulur. Bunlar sahiplik FK’si değildir: bir hayvanın sahibi `EvcilHayvanlar → HayvanSahipleri → AspNetUsers` üzerinden belirlenir. Rol ve nesne bazlı erişimin son kararı sunucudaki yetkilendirme/servis katmanındadır.

## Tablo listesi

| Grup | SQLite tabloları |
| --- | --- |
| Klinik alanı (14) | `Klinikler`, `KlinikCalismaSaatleri`, `Hizmetler`, `Veterinerler`, `Uzmanliklar`, `VeterinerUzmanliklari`, `VeterinerHizmetleri`, `VeterinerMusaitlikleri`, `HayvanSahipleri`, `EvcilHayvanlar`, `KlinikHastaKayitlari`, `AsiKayitlari`, `MuayeneKayitlari`, `Randevular` |
| Identity (7) | `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` |
| EF altyapısı (2) | `__EFMigrationsHistory`, `__EFMigrationsLock` |

EF altyapı tabloları migration geçmişi ve migration kilidi içindir; uygulama entity’lerine FK ile bağlanmaz. Tüm 23 tablonun seçilmiş kolonlarını ve 34 FK kısıtını içeren tek parça Mermaid kaynağı: [er-model.mmd](er-model.mmd).

## Gerçek foreign key listesi

Her satır SQLite `PRAGMA foreign_key_list` çıktısındaki **bir kısıttır**. Birleşik FK’nin kolonları aynı sırayla yazılmıştır. `RESTRICT` bağlı kayıt varken silmeyi engeller; Identity yardımcı tablolarındaki `CASCADE`, üst Identity kaydı silindiğinde ilişkili yardımcı satırın da silinmesidir.

| Bağımlı tablo | FK alanları | Başvurulan tablo ve alanlar | Silme davranışı |
| --- | --- | --- | --- |
| `AsiKayitlari` | `EvcilHayvanId, KlinikId` | `KlinikHastaKayitlari(EvcilHayvanId, KlinikId)` | `RESTRICT` |
| `AsiKayitlari` | `EvcilHayvanId` | `EvcilHayvanlar(Id)` | `RESTRICT` |
| `AsiKayitlari` | `OlusturanKullaniciId` | `AspNetUsers(Id)` | `RESTRICT` |
| `AspNetRoleClaims` | `RoleId` | `AspNetRoles(Id)` | `CASCADE` |
| `AspNetUserClaims` | `UserId` | `AspNetUsers(Id)` | `CASCADE` |
| `AspNetUserLogins` | `UserId` | `AspNetUsers(Id)` | `CASCADE` |
| `AspNetUserRoles` | `UserId` | `AspNetUsers(Id)` | `CASCADE` |
| `AspNetUserRoles` | `RoleId` | `AspNetRoles(Id)` | `CASCADE` |
| `AspNetUserTokens` | `UserId` | `AspNetUsers(Id)` | `CASCADE` |
| `EvcilHayvanlar` | `HayvanSahibiId` | `HayvanSahipleri(Id)` | `RESTRICT` |
| `HayvanSahipleri` | `ApplicationUserId` | `AspNetUsers(Id)` | `RESTRICT` |
| `Hizmetler` | `KlinikId` | `Klinikler(Id)` | `RESTRICT` |
| `KlinikCalismaSaatleri` | `KlinikId` | `Klinikler(Id)` | `RESTRICT` |
| `KlinikHastaKayitlari` | `KlinikId` | `Klinikler(Id)` | `RESTRICT` |
| `KlinikHastaKayitlari` | `EvcilHayvanId` | `EvcilHayvanlar(Id)` | `RESTRICT` |
| `KlinikHastaKayitlari` | `OlusturanKullaniciId` | `AspNetUsers(Id)` | `RESTRICT` |
| `MuayeneKayitlari` | `VeterinerId, KlinikId` | `Veterinerler(Id, KlinikId)` | `RESTRICT` |
| `MuayeneKayitlari` | `RandevuId, EvcilHayvanId, KlinikId, VeterinerId, MuayeneTarihi` | `Randevular(Id, EvcilHayvanId, KlinikId, VeterinerId, RandevuTarihi)` | `RESTRICT` |
| `MuayeneKayitlari` | `EvcilHayvanId, KlinikId` | `KlinikHastaKayitlari(EvcilHayvanId, KlinikId)` | `RESTRICT` |
| `MuayeneKayitlari` | `EvcilHayvanId` | `EvcilHayvanlar(Id)` | `RESTRICT` |
| `MuayeneKayitlari` | `OlusturanKullaniciId` | `AspNetUsers(Id)` | `RESTRICT` |
| `Randevular` | `VeterinerId, KlinikId` | `Veterinerler(Id, KlinikId)` | `RESTRICT` |
| `Randevular` | `EvcilHayvanId, KlinikId` | `KlinikHastaKayitlari(EvcilHayvanId, KlinikId)` | `RESTRICT` |
| `Randevular` | `HizmetId, KlinikId` | `Hizmetler(Id, KlinikId)` | `RESTRICT` |
| `Randevular` | `SonIslemKullaniciId` | `AspNetUsers(Id)` | `RESTRICT` |
| `Randevular` | `OnayRedKullaniciId` | `AspNetUsers(Id)` | `RESTRICT` |
| `Randevular` | `OlusturanKullaniciId` | `AspNetUsers(Id)` | `RESTRICT` |
| `VeterinerHizmetleri` | `VeterinerId, KlinikId` | `Veterinerler(Id, KlinikId)` | `RESTRICT` |
| `VeterinerHizmetleri` | `HizmetId, KlinikId` | `Hizmetler(Id, KlinikId)` | `RESTRICT` |
| `VeterinerMusaitlikleri` | `VeterinerId` | `Veterinerler(Id)` | `RESTRICT` |
| `VeterinerUzmanliklari` | `VeterinerId` | `Veterinerler(Id)` | `RESTRICT` |
| `VeterinerUzmanliklari` | `UzmanlikId` | `Uzmanliklar(Id)` | `RESTRICT` |
| `Veterinerler` | `KlinikId` | `Klinikler(Id)` | `RESTRICT` |
| `Veterinerler` | `ApplicationUserId` | `AspNetUsers(Id)` | `RESTRICT` |

## Migration ve bütünlük

Uygulanan kaynak sırası:

1. `20261128073605_InitialCreate`
2. `20261201200813_AddClinicAndServices`
3. `20261204101029_AddVeterinarianManagement`
4. `20261205181403_AddIdentityAndAccountLinks`
5. `20261209100311_AddHealthRecordsAndClinicPatients`
6. `20261211204120_AddAppointmentSchedulingAndExamLinks`
7. `20261216203804_EnablePendingAppointmentEditing`

Son migration yeni tablo eklemez; bekleyen randevunun güvenli düzenlenmesi için Snapshot tetikleyicisini değiştirir. Toplam yedi tetikleyici çakışma, durum, hizmet snapshot’ı ve muayene–randevu kurallarını destekler. Diyagram hazırlanırken migration veya veritabanı değiştirilmemiştir.

## Kaynak dosyalar

- [ApplicationDbContext.cs](../Data/ApplicationDbContext.cs): Identity tabanı, profil/klinik/hizmet/hayvan ilişkileri.
- [VeterinerModelConfiguration.cs](../Data/VeterinerModelConfiguration.cs): uzmanlık, hizmet ataması, müsaitlik ve birleşik klinik anahtarları.
- [SaglikModelConfiguration.cs](../Data/SaglikModelConfiguration.cs): klinik hasta dosyası, aşı ve muayene ilişkileri.
- [RandevuModelConfiguration.cs](../Data/RandevuModelConfiguration.cs): randevu FK’leri, ücret dönüşümü ve muayene bire bir bağı.
- [Entity sınıfları](../Models/Entities) ve [ApplicationUser.cs](../Models/Identity/ApplicationUser.cs).
- [Migration kaynakları](../Data/Migrations).
