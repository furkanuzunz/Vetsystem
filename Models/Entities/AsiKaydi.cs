namespace Vetsystem.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public int KlinikId { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateOnly UygulamaTarihi { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    public string? Aciklama { get; set; }
    public string OlusturanKullaniciId { get; set; } = string.Empty;
    public DateTimeOffset OlusturulmaZamani { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public KlinikHastaKaydi KlinikHastaKaydi { get; set; } = null!;
}
