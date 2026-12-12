namespace Vetsystem.Models.Entities;

public enum MuayeneKaynakTuru
{
    GecmisKayit = 0,
    Randevu = 1
}

public class MuayeneKaydi
{
    public int Id { get; set; }
    public int? RandevuId { get; set; }
    public Randevu? Randevu { get; set; }
    public int EvcilHayvanId { get; set; }
    public int KlinikId { get; set; }
    public int VeterinerId { get; set; }
    public DateOnly MuayeneTarihi { get; set; }
    public string Sikayet { get; set; } = string.Empty;
    public string? KlinikGozlem { get; set; }
    public string? TaniNotu { get; set; }
    public string? TedaviOneriNotu { get; set; }
    public MuayeneKaynakTuru Kaynak { get; set; }
    public string OlusturanKullaniciId { get; set; } = string.Empty;
    public DateTimeOffset OlusturulmaZamani { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public Veteriner Veteriner { get; set; } = null!;
    public KlinikHastaKaydi KlinikHastaKaydi { get; set; } = null!;
}
