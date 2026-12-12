namespace Vetsystem.Models.Entities;

public enum RandevuDurumu
{
    OnayBekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    IptalEdildi = 3,
    Tamamlandi = 4
}

public class Randevu
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public int EvcilHayvanId { get; set; }
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    // Gün ve saatler Europe/Istanbul duvar saatidir; audit zamanları UTC'dir.
    public DateOnly RandevuTarihi { get; set; }
    public TimeOnly BaslangicSaati { get; set; }
    public TimeOnly BitisSaati { get; set; }
    public int HizmetSuresiDakika { get; set; }
    public decimal HizmetUcreti { get; set; }
    public RandevuDurumu Durum { get; set; }
    public string OlusturanKullaniciId { get; set; } = string.Empty;
    public DateTimeOffset OlusturulmaZamani { get; set; }
    public string? Aciklama { get; set; }
    public string? OnayRedKullaniciId { get; set; }
    public DateTimeOffset? OnayRedZamani { get; set; }
    public string? SonIslemKullaniciId { get; set; }
    public DateTimeOffset? SonIslemZamani { get; set; }
    public string? IslemNotu { get; set; }
    public KlinikHastaKaydi KlinikHastaKaydi { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
    public MuayeneKaydi? MuayeneKaydi { get; set; }
}
