using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class MusaitlikInputModel : IValidatableObject
{
    [Display(Name = "Gün")]
    [Range(0, 6, ErrorMessage = "Geçerli bir hafta günü seçiniz.")]
    [Required(ErrorMessage = "Geçerli bir hafta günü seçiniz.")]
    public DayOfWeek Gun { get; set; }
    [Display(Name = "Başlangıç saati"), DataType(DataType.Time)]
    [Required(ErrorMessage = "Başlangıç saati gereklidir.")]
    public TimeOnly? BaslangicSaati { get; set; }
    [Display(Name = "Bitiş saati"), DataType(DataType.Time)]
    [Required(ErrorMessage = "Bitiş saati gereklidir.")]
    public TimeOnly? BitisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (BaslangicSaati is { } baslangic && BitisSaati is { } bitis)
        {
            if (bitis <= baslangic)
                yield return new ValidationResult(
                    "Bitiş başlangıçtan sonra olmalıdır; " +
                    "gece vardiyası desteklenmiyor.",
                    [nameof(BitisSaati)]);
            if (baslangic.Ticks % TimeSpan.TicksPerMinute != 0 ||
                bitis.Ticks % TimeSpan.TicksPerMinute != 0)
                yield return new ValidationResult(
                    "Saatleri dakika hassasiyetinde giriniz.",
                    [nameof(BaslangicSaati), nameof(BitisSaati)]);
        }
    }
}
