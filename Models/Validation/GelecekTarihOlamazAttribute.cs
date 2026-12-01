using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Vetsystem.Models.Validation;

public sealed class GelecekTarihOlamazAttribute : ValidationAttribute,
    IClientModelValidator
{
    public GelecekTarihOlamazAttribute()
        : base("Doğum tarihi gelecekte olamaz.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || value is DateOnly date &&
        date <= DateOnly.FromDateTime(DateTime.Today);

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-notfuture", ErrorMessageString);
        context.Attributes.TryAdd("data-val-notfuture-today",
            DateTime.Today.ToString("yyyy-MM-dd"));
    }
}
