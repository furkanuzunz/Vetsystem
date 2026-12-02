using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Vetsystem.Models.Validation;

public sealed class KurusHassasiyetiAttribute : ValidationAttribute,
    IClientModelValidator
{
    public KurusHassasiyetiAttribute()
        : base("Ücret en fazla iki ondalık basamak içerebilir.") { }

    public override bool IsValid(object? value) =>
        value is null || value is decimal tutar &&
        decimal.Round(tutar, 2) == tutar;

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-kurus", ErrorMessageString);
    }
}
