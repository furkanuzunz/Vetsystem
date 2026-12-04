namespace Vetsystem.Models.Entities;

public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    // Her iki FK aynı klinik değerini paylaşır; çapraz klinik ataması yapılamaz.
    public int KlinikId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;
    public Hizmet Hizmet { get; set; } = null!;
}
