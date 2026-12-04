namespace Vetsystem.Models.Entities;

public class VeterinerUzmanlik
{
    public int VeterinerId { get; set; }
    public int UzmanlikId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;
    public Uzmanlik Uzmanlik { get; set; } = null!;
}
