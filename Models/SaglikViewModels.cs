using Vetsystem.Models.Entities;

namespace Vetsystem.Models;

public record SaglikHayvanSecenegi(int Id, string Ad);
public record SaglikKlinikSecenegi(int Id, string Ad);
public record SaglikVeterinerSecenegi(
    int Id, int KlinikId, string Ad, bool KayitIcinSecilebilir = true);

public record SaglikFormSecenekleri(
    IReadOnlyList<SaglikHayvanSecenegi> Hayvanlar,
    IReadOnlyList<SaglikKlinikSecenegi> Klinikler,
    IReadOnlyList<SaglikVeterinerSecenegi> Veterinerler);

public record KlinikHastaSatiri(
    int EvcilHayvanId, string HayvanAdi, int KlinikId, string KlinikAdi,
    bool Ayrilabilir);

public record AsiKaydiGorunumu(
    int Id, int EvcilHayvanId, string HayvanAdi,
    int KlinikId, string KlinikAdi, string AsiAdi,
    DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi,
    string? Aciklama, string OlusturanKullaniciAdi,
    bool Duzenlenebilir, bool Silinebilir, bool Yaklasiyor);

public record MuayeneKaydiGorunumu(
    int Id, int EvcilHayvanId, string HayvanAdi,
    int KlinikId, string KlinikAdi, int VeterinerId, string VeterinerAdi,
    DateOnly MuayeneTarihi, string Sikayet, string? KlinikGozlem,
    string? TaniNotu, string? TedaviOneriNotu, MuayeneKaynakTuru Kaynak,
    string OlusturanKullaniciAdi, bool Duzenlenebilir, bool Silinebilir,
    int? RandevuId = null);

public record HayvanSaglikOzeti(
    int EvcilHayvanId, string HayvanAdi, string Tur,
    IReadOnlyList<KlinikHastaSatiri> KlinikBaglari,
    IReadOnlyList<AsiKaydiGorunumu> Asilar,
    IReadOnlyList<MuayeneKaydiGorunumu> Muayeneler);
