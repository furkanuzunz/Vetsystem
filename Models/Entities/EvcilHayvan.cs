using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.Entities;

public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı gereklidir.")]
    [StringLength(80)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür gereklidir.")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Irk { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? DogumTarihi { get; set; }

    [Range(0.01, 1000,
        ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
    public double Kilo { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Bir hayvan sahibi seçilmelidir.")]
    public int HayvanSahibiId { get; set; }

    public HayvanSahibi HayvanSahibi { get; set; } = null!;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi gelecekte olamaz.",
                new[] { nameof(DogumTarihi) });
        }
    }
}
