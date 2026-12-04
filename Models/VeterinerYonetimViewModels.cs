using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Models;

public record VeterinerListeViewModel(string? Arama, Klinik? Klinik,
    IReadOnlyList<Veteriner> Veterinerler);

public class VeterinerFormViewModel : VeterinerInputModel
{
    [BindNever, ValidateNever]
    public string? KlinikAdi { get; set; }
}

public class VeterinerAtamaFormViewModel : VeterinerAtamaInputModel
{
    [BindNever, ValidateNever]
    public Veteriner Veteriner { get; set; } = null!;
    [BindNever, ValidateNever]
    public IReadOnlyList<Uzmanlik> UzmanlikSecenekleri { get; set; } = [];
    [BindNever, ValidateNever]
    public IReadOnlyList<Hizmet> HizmetSecenekleri { get; set; } = [];
}

public class MusaitlikFormViewModel : MusaitlikInputModel
{
    [BindNever, ValidateNever]
    public Veteriner Veteriner { get; set; } = null!;
}
