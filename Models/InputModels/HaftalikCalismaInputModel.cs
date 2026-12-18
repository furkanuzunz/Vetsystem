using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class HaftalikCalismaInputModel : IValidatableObject
{
    public List<CalismaGunuInputModel> Gunler { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Gunler is null || Gunler.Count != 7 ||
            Gunler.Any(g => g is null) ||
            Gunler.Select(g => g.Gun).Distinct().Count() != 7)
            yield return new ValidationResult(
                "Haftanın yedi günü birer kez gönderilmelidir.");
    }
}

public class CalismaGunuInputModel : IValidatableObject
{
    [Range(0, 6, ErrorMessage = "Geçerli bir hafta günü seçilmelidir.")]
    [Required(ErrorMessage = "Geçerli bir hafta günü seçilmelidir.")]
    public DayOfWeek Gun { get; set; }
    [Required(ErrorMessage = "{0} alanı gereklidir.")]
    public bool Kapali { get; set; }
    [Display(Name = "Açılış saati"), DataType(DataType.Time)]
    public TimeOnly? AcilisSaati { get; set; }
    [Display(Name = "Kapanış saati"), DataType(DataType.Time)]
    public TimeOnly? KapanisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Kapali) yield break;
        if (AcilisSaati is null || KapanisSaati is null)
            yield return new ValidationResult(
                "Açık günlerde açılış ve kapanış saati gereklidir.",
                [nameof(AcilisSaati), nameof(KapanisSaati)]);
        else if (KapanisSaati <= AcilisSaati)
            yield return new ValidationResult(
                "Kapanış saati açılıştan sonra olmalıdır; " +
                "gece vardiyası yoktur.",
                [nameof(KapanisSaati)]);
        if (AcilisSaati is { } acilis &&
            acilis.Ticks % TimeSpan.TicksPerMinute != 0 ||
            KapanisSaati is { } kapanis &&
            kapanis.Ticks % TimeSpan.TicksPerMinute != 0)
            yield return new ValidationResult(
                "Saatleri dakika hassasiyetinde girin.",
                [nameof(AcilisSaati), nameof(KapanisSaati)]);
    }
}
