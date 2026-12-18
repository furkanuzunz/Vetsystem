using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class KlinikInputModel
{
    [Display(Name = "Yeni randevu kabul ediyor")]
    [Required(ErrorMessage = "{0} alanı gereklidir.")]
    public bool Aktif { get; set; } = true;
    [Display(Name = "Klinik adı"), Required(ErrorMessage = "Klinik adı gereklidir.")]
    [StringLength(120, ErrorMessage = "Ad en fazla 120 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
    [Display(Name = "Telefon"), Required(ErrorMessage = "Telefon gereklidir.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string Telefon { get; set; } = string.Empty;
    [Display(Name = "E-posta")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    public string? Eposta { get; set; }
    [Display(Name = "Adres"), Required(ErrorMessage = "Adres gereklidir.")]
    [StringLength(500, ErrorMessage = "Adres en fazla 500 karakter olabilir.")]
    public string Adres { get; set; } = string.Empty;
    [Display(Name = "Açıklama")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Aciklama { get; set; }
}
