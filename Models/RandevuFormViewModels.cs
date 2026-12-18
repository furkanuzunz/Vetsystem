using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Models;

public record RandevuListeViewModel(
    DateOnly? Tarih, int? VeterinerId, RandevuDurumu? Durum,
    RandevuSecenekleri Secenekler, IReadOnlyList<RandevuGorunumu> Kayitlar);

public class RandevuFormViewModel : RandevuInputModel
{
    [BindNever, ValidateNever]
    public RandevuSecenekleri Secenekler { get; set; } = new([], [], []);
    [BindNever, ValidateNever]
    public RandevuMusaitlikGorunumu? Musaitlik { get; set; }
    [BindNever, ValidateNever]
    public DateOnly Bugun { get; set; }
}

public class RandevuIslemFormViewModel : RandevuIslemInputModel
{
    [BindNever, ValidateNever]
    public RandevuGorunumu Kayit { get; set; } = null!;
    [BindNever, ValidateNever]
    public string IslemAction { get; set; } = string.Empty;
    [BindNever, ValidateNever]
    public string IslemAdi { get; set; } = string.Empty;
    [BindNever, ValidateNever]
    public string Aciklama { get; set; } = string.Empty;
}

public class RandevuMuayeneFormViewModel : RandevuMuayeneInputModel
{
    [BindNever, ValidateNever]
    public RandevuGorunumu Randevu { get; set; } = null!;
}

public class RandevuDuzenleViewModel : RandevuDuzenleInputModel
{
    [BindNever, ValidateNever]
    public int Id { get; set; }
    [BindNever, ValidateNever]
    public RandevuSecenekleri Secenekler { get; set; } = new([], [], []);
    [BindNever, ValidateNever]
    public DateOnly Bugun { get; set; }
}

public class RandevuSilViewModel
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Kayıt sürümü eksik. Sayfayı yeniden açınız.")]
    public string KayitSurumu { get; set; } = string.Empty;
    [BindNever, ValidateNever]
    public RandevuGorunumu Kayit { get; set; } = null!;
}
