using System.ComponentModel.DataAnnotations;
using Vetsystem.Models.Validation;

namespace Vetsystem.Models.Entities;

public class Hizmet
{
    public int Id { get; set; }
    [Required, StringLength(120)]
    public string Ad { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Aciklama { get; set; }
    [Range(1, 1440)]
    public int SureDakika { get; set; }
    [Range(typeof(decimal), "0", "1000000"), KurusHassasiyeti]
    public decimal Ucret { get; set; }
    public bool Aktif { get; set; }
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;
    public ICollection<VeterinerHizmet> Veterinerler { get; set; } = [];
}
