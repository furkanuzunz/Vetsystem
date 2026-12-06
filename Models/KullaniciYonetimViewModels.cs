using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Vetsystem.Security;

namespace Vetsystem.Models;

public record KullaniciSatiri(string Id, string KullaniciAdi,
    string? Eposta, string Roller);
public record HesapBagSecenegi(int Id, string Ad);

public class KullaniciYetkiInputModel : IValidatableObject
{
    [Display(Name = "Rol"), Required(ErrorMessage = "Rol seçiniz.")]
    public string Rol { get; set; } = Roller.Uye;
    [Display(Name = "Hayvan sahibi profili")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir sahip seçiniz.")]
    public int? HayvanSahibiId { get; set; }
    [Display(Name = "Veteriner hekim profili")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hekim seçiniz.")]
    public int? VeterinerId { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!Roller.TumRoller.Contains(Rol))
            yield return new ValidationResult("Geçerli bir rol seçiniz.", [nameof(Rol)]);
        if (Rol == Roller.Veteriner && VeterinerId is null)
            yield return new ValidationResult(
                "Veteriner rolü için hekim profili seçiniz.", [nameof(VeterinerId)]);
    }
}

public class KullaniciYetkiFormViewModel : KullaniciYetkiInputModel
{
    [BindNever, ValidateNever]
    public string KullaniciAdi { get; set; } = string.Empty;
    [BindNever, ValidateNever]
    public IReadOnlyList<HesapBagSecenegi> Sahipler { get; set; } = [];
    [BindNever, ValidateNever]
    public IReadOnlyList<HesapBagSecenegi> Hekimler { get; set; } = [];
}
