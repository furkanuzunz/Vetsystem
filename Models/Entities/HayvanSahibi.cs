using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.Entities;

public class HayvanSahibi
{
    public string? ApplicationUserId { get; set; }
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad gereklidir.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad gereklidir.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon gereklidir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    public string Telefon { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(254)]
    public string? Eposta { get; set; }

    // Klinik profili hesaptan ayrıdır; ApplicationUserId boş kalabilir.
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; }
        = new List<EvcilHayvan>();
}
