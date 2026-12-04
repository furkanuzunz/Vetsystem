using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.Entities;

public class Uzmanlik
{
    public int Id { get; set; }
    [Required, StringLength(120)]
    public string Ad { get; set; } = string.Empty;
    [Required, StringLength(120)]
    public string NormalizeAd { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Aciklama { get; set; }
    public ICollection<VeterinerUzmanlik> Veterinerler { get; set; } = [];
}
