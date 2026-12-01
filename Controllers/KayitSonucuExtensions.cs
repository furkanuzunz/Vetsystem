using Microsoft.AspNetCore.Mvc.ModelBinding;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

internal static class KayitSonucuExtensions
{
    public static void HatalariEkle(
        this ModelStateDictionary modelState, KayitSonucu sonuc)
    {
        foreach (var hata in sonuc.Hatalar)
        {
            foreach (var alan in hata.MemberNames.DefaultIfEmpty(""))
                modelState.AddModelError(alan,
                    hata.ErrorMessage ?? "Kayıt işlemi tamamlanamadı.");
        }
    }
}
