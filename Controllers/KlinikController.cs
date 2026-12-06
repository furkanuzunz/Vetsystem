using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;

namespace Vetsystem.Controllers;

[Microsoft.AspNetCore.Authorization.AllowAnonymous]
public class KlinikController : Controller
{
    public IActionResult Ornek()
    {
        // Bu kayıtlar her istekte yeniden oluşturulur; veritabanı kullanılmaz.
        var model = new KlinikOrnekViewModel
        {
            KlinikAdi = "Vetsystem Örnek Kliniği",
            Hastalar = new List<OrnekHastaViewModel>
            {
                new()
                {
                    Ad = "Mavi", Tur = "Kedi",
                    Aciklama = "Tanıtım için örnek hasta"
                },
                new()
                {
                    Ad = "Zeytin", Tur = "Köpek",
                    Aciklama = "Tanıtım için örnek hasta"
                },
                new()
                {
                    Ad = "Pati", Tur = "Kedi",
                    Aciklama = "Tanıtım için örnek hasta"
                }
            }
        };

        return View(model);
    }
}
