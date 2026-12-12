using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.Entities;

public class Klinik
{
    public int Id { get; set; }
    public bool Aktif { get; set; } = true;
    [Required, StringLength(120)]
    public string Ad { get; set; } = string.Empty;
    [Required, Phone, StringLength(20)]
    public string Telefon { get; set; } = string.Empty;
    [EmailAddress, StringLength(254)]
    public string? Eposta { get; set; }
    [Required, StringLength(500)]
    public string Adres { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Aciklama { get; set; }
    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; }
        = new List<KlinikCalismaSaati>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = [];
}
