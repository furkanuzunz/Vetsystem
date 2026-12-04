using System.ComponentModel.DataAnnotations;

namespace Vetsystem.Models.InputModels;

public class VeterinerAtamaInputModel : IValidatableObject
{
    public List<int> UzmanlikIdleri { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var (degerler, alan) in new[]
        {
            (UzmanlikIdleri, nameof(UzmanlikIdleri)),
            (HizmetIdleri, nameof(HizmetIdleri))
        })
        {
            if (degerler is null || degerler.Count > 200 ||
                degerler.Any(id => id <= 0))
                yield return new ValidationResult(
                    "Geçerli seçimler gönderin; en fazla 200 kayıt seçilebilir.", [alan]);
            else if (degerler.Distinct().Count() != degerler.Count)
                yield return new ValidationResult(
                    "Aynı kayıt birden fazla kez atanamaz.", [alan]);
        }
    }
}
