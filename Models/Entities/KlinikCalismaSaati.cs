namespace Vetsystem.Models.Entities;

public class KlinikCalismaSaati
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public DayOfWeek Gun { get; set; }
    public TimeOnly? AcilisSaati { get; set; }
    public TimeOnly? KapanisSaati { get; set; }
    public bool Kapali { get; set; }
    public Klinik Klinik { get; set; } = null!;
}
