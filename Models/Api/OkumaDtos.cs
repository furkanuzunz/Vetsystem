namespace Vetsystem.Models.Api;

public sealed record SayfalanmisSonucDto<T>(
    IReadOnlyList<T> Kayitlar, int Page, int PageSize, int ToplamKayit);

public sealed record UzmanlikDto(int Id, string Ad);
public sealed record HizmetOzetiDto(
    int Id, string Ad, int SureDakika, decimal Ucret, bool Aktif);
public sealed record VeterinerDto(
    int Id, string Ad, string Soyad, int KlinikId, string KlinikAdi, bool Aktif,
    IReadOnlyList<UzmanlikDto> Uzmanliklar, IReadOnlyList<HizmetOzetiDto> Hizmetler);
public sealed record EvcilHayvanDto(
    int Id, string Ad, string Tur, string? Irk, DateOnly? DogumTarihi, double Kilo);
public sealed record AsiKaydiDto(
    int Id, int EvcilHayvanId, int KlinikId, string AsiAdi,
    DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi, string? Aciklama);
public sealed record MuayeneKaydiDto(
    int Id, int EvcilHayvanId, int KlinikId, int VeterinerId, string VeterinerAdi,
    DateOnly MuayeneTarihi, string Sikayet, string? KlinikGozlem,
    string? TaniNotu, string? TedaviOneriNotu, int? RandevuId, string Kaynak);

public sealed record VeterinerRaporSatiriDto(
    int VeterinerId, string VeterinerAdi, int RandevuSayisi);
public sealed record RandevuRaporDto(
    DateOnly? BaslangicTarihi, DateOnly? BitisTarihi,
    int ToplamRandevuSayisi, int BekleyenRandevuSayisi,
    int OnaylananRandevuSayisi, int ReddedilenRandevuSayisi,
    int IptalEdilenRandevuSayisi, int TamamlananRandevuSayisi,
    decimal TamamlananRandevularinKayitliUcretToplami,
    SayfalanmisSonucDto<VeterinerRaporSatiriDto> Veterinerler);
public sealed record HizmetRaporSatiriDto(
    int HizmetId, string HizmetAdi, int RandevuSayisi,
    int TamamlananRandevuSayisi, decimal TamamlananRandevularinKayitliUcretToplami);
public sealed record HizmetRaporDto(
    DateOnly? BaslangicTarihi, DateOnly? BitisTarihi,
    SayfalanmisSonucDto<HizmetRaporSatiriDto> Hizmetler);
