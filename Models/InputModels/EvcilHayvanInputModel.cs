using System.ComponentModel.DataAnnotations;
using Vetsystem.Models.Validation;

namespace Vetsystem.Models.InputModels;

public class EvcilHayvanInputModel
{
    [Display(Name = "Ad")]
    [Required(ErrorMessage = "Hayvanın adı gereklidir.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    [Required(ErrorMessage = "Tür gereklidir.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    public string Tur { get; set; } = string.Empty;

    [Display(Name = "Irk")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum tarihi")]
    [DataType(DataType.Date)]
    [GelecekTarihOlamaz]
    public DateOnly? DogumTarihi { get; set; }

    [Display(Name = "Kilo (kg)")]
    [Required(ErrorMessage = "Kilo gereklidir.")]
    [Range(0.01, 1000,
        ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
    public double? Kilo { get; set; }

    [Display(Name = "Hayvan sahibi")]
    [Required(ErrorMessage = "Bir hayvan sahibi seçilmelidir.")]
    [Range(1, int.MaxValue,
        ErrorMessage = "Bir hayvan sahibi seçilmelidir.")]
    public int HayvanSahibiId { get; set; }
}
