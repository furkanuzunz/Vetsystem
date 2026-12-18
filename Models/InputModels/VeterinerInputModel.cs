using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class VeterinerInputModel
{
    [Display(Name = "Ad"), Required(ErrorMessage = "Ad gereklidir.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
    [Display(Name = "Soyad"), Required(ErrorMessage = "Soyad gereklidir.")]
    [StringLength(80, ErrorMessage = "Soyad en fazla 80 karakter olabilir.")]
    public string Soyad { get; set; } = string.Empty;
    [Display(Name = "Telefon"), Required(ErrorMessage = "Telefon gereklidir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string Telefon { get; set; } = string.Empty;
    [Display(Name = "E-posta"), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [StringLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    public string? Eposta { get; set; }
    [Display(Name = "Açıklama")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Aciklama { get; set; }
    [Display(Name = "Aktif")]
    [Required(ErrorMessage = "{0} alanı gereklidir.")]
    public bool Aktif { get; set; } = true;
    [Range(1, int.MaxValue, ErrorMessage = "Önce klinik bilgilerini kaydedin.")]
    [Required(ErrorMessage = "Önce klinik bilgilerini kaydedin.")]
    public int KlinikId { get; set; }
}
