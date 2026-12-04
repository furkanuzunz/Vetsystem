using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class UzmanlikInputModel
{
    [Display(Name = "Uzmanlık adı")]
    [Required(ErrorMessage = "Uzmanlık adı gereklidir.")]
    [StringLength(120, ErrorMessage = "Uzmanlık adı en fazla 120 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;
    [Display(Name = "Açıklama")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    public string? Aciklama { get; set; }
}
