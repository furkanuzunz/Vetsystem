using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Models;

public record HayvanSahibiSatiri(
    int Id, string Ad, string Soyad, string Telefon,
    string? Eposta, int HayvanSayisi);

public record SahipSecenegi(int Id, string AdSoyad);

public record HayvanSahibiListeViewModel(
    string? Arama, IReadOnlyList<HayvanSahibiSatiri> Kayitlar)
{
    public HayvanSahibi? UyeProfili { get; init; }
}

public record EvcilHayvanListeViewModel(
    string? Arama, IReadOnlyList<EvcilHayvan> Kayitlar);

public class EvcilHayvanFormViewModel : EvcilHayvanInputModel
{
    [BindNever, ValidateNever]
    public IReadOnlyList<SelectListItem> Sahipler { get; set; }
        = Array.Empty<SelectListItem>();
}
