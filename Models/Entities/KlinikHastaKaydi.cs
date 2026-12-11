namespace Vetsystem.Models.Entities;

// Eski hayvanlar kendiliğinden bir kliniğe bağlanmaz; bağı Admin kurar.
public class KlinikHastaKaydi
{
    public int EvcilHayvanId { get; set; }
    public int KlinikId { get; set; }
    public string OlusturanKullaniciId { get; set; } = string.Empty;
    public DateTimeOffset OlusturulmaZamani { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public Klinik Klinik { get; set; } = null!;
}
