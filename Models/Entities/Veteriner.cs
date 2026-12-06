using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.Entities;

public class Veteriner
{
    public string? ApplicationUserId { get; set; }
    public int Id { get; set; }
    [Required, StringLength(80)]
    public string Ad { get; set; } = string.Empty;
    [Required, StringLength(80)]
    public string Soyad { get; set; } = string.Empty;
    [Required, Phone, StringLength(20)]
    public string Telefon { get; set; } = string.Empty;
    [EmailAddress, StringLength(254)]
    public string? Eposta { get; set; }
    [StringLength(2000)]
    public string? Aciklama { get; set; }
    public bool Aktif { get; set; } = true;
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;
    // Hekim kaydı hesaptan ayrıdır; ApplicationUserId isteğe bağlı bağdır.
    public ICollection<VeterinerUzmanlik> Uzmanliklar { get; set; } = [];
    public ICollection<VeterinerHizmet> Hizmetler { get; set; } = [];
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = [];
}
