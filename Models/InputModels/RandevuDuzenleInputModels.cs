using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class RandevuDuzenleInputModel : RandevuInputModel
{
    [Required(ErrorMessage = "Kayıt sürümü eksik. Sayfayı yeniden açınız.")]
    [RegularExpression("^[A-F0-9]{64}$", ErrorMessage = "Kayıt sürümü geçersiz. Sayfayı yenileyiniz.")]
    public string KayitSurumu { get; set; } = string.Empty;
}
