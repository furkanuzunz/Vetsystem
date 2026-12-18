using Vetsystem.Models.Entities;

namespace Vetsystem.Models;

public record RandevuHizmetSecenegi(
    int Id, int KlinikId, string Ad, string KlinikAdi, int SureDakika, decimal Ucret);
public record RandevuVeterinerSecenegi(int Id, int KlinikId, string Ad);
public record RandevuSecenekleri(
    IReadOnlyList<SaglikHayvanSecenegi> Hayvanlar,
    IReadOnlyList<RandevuHizmetSecenegi> Hizmetler,
    IReadOnlyList<RandevuVeterinerSecenegi> Veterinerler);
public record RandevuCalismaAraligi(TimeOnly BaslangicSaati, TimeOnly BitisSaati);
public record RandevuMusaitlikGorunumu(
    DateOnly Tarih, IReadOnlyList<RandevuCalismaAraligi> CalismaAraliklari,
    IReadOnlyList<TimeOnly> BaslangicSaatleri, string? Mesaj);

public sealed record RandevuGorunumu
{
    public string KayitSurumu { get; init; } = string.Empty;
    public bool Duzenlenebilir { get; init; }
    public bool Silinebilir { get; init; }
    public int Id { get; init; }
    public int KlinikId { get; init; }
    public string KlinikAdi { get; init; } = string.Empty;
    public int EvcilHayvanId { get; init; }
    public string HayvanAdi { get; init; } = string.Empty;
    public int VeterinerId { get; init; }
    public string VeterinerAdi { get; init; } = string.Empty;
    public int HizmetId { get; init; }
    public string HizmetAdi { get; init; } = string.Empty;
    public DateOnly RandevuTarihi { get; init; }
    public TimeOnly BaslangicSaati { get; init; }
    public TimeOnly BitisSaati { get; init; }
    public int HizmetSuresiDakika { get; init; }
    public decimal HizmetUcreti { get; init; }
    public RandevuDurumu Durum { get; init; }
    public DateTimeOffset OlusturulmaZamani { get; init; }
    public string? Aciklama { get; init; }
    public DateTimeOffset? OnayRedZamani { get; init; }
    public string? IslemNotu { get; init; }
    public int? MuayeneKaydiId { get; init; }
    // Yalnız görünüm bilgisi; kalıcı randevu durumu veya işlem yetkisi değildir.
    public bool OnaySuresiGecmis { get; init; }
    public bool Onaylanabilir { get; init; }
    public bool Reddedilebilir { get; init; }
    public bool IptalEdilebilir { get; init; }
    public bool Tamamlanabilir { get; init; }
    public bool MuayeneEklenebilir { get; init; }
}
