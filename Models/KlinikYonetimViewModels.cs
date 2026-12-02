using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Models;

public record HizmetListeViewModel(string? Arama, Klinik? Klinik,
    IReadOnlyList<Hizmet> Hizmetler);

public class HizmetFormViewModel : HizmetInputModel
{
    [BindNever, ValidateNever]
    public string? KlinikAdi { get; set; }
}

public static class HaftaGunleri
{
    public static readonly DayOfWeek[] Sira =
    [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
     DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    public static string Ad(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi", DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba", DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma", DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar", _ => "Geçersiz gün"
    };
}
